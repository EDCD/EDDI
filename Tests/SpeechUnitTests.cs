using EddiDataDefinitions;
using EddiSpeechResponder;
using EddiSpeechService;
using EddiSpeechService.SpeechConversions;
using EddiSpeechService.SpeechPreparation;
using EddiSpeechService.SpeechSynthesizers;
using EddiVoiceAttackResponder;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Threading;
using System.Threading.Tasks;
using Utilities;

namespace Tests
{
    [TestClass, TestCategory("UnitTests")]
    public class SpeechUnitTests : TestBase
    {

        [TestInitialize]
        public void start()
        {
            MakeSafe();
        }

        private string CondenseSpaces(string s)
        {
            return GeneratedRegex.WhiteSpaceRegex().Replace(s, " ");
        }

        [TestMethod]
        [DataRow( "OneCore default", "SAPI default", "OneCore default" )]
        [DataRow( "onecore DEFAULT", "SAPI default", "OneCore default" )]
        [DataRow( null, "SAPI default", "SAPI default" )]
        [DataRow( "", "SAPI default", "SAPI default" )]
        [DataRow( "Unavailable OneCore default", "SAPI default", "SAPI default" )]
        [DataRow( "Unavailable OneCore default", "Unavailable SAPI default", null )]
        [DataRow( null, null, null )]
        public void DefaultVoice_PrefersValidatedOneCoreDefaultWithSapiFallback (
            string oneCoreDefault, string sapiDefault, string expected )
        {
            using var manager = new SpeechManager( null, [] );
            var culture = System.Globalization.CultureInfo.GetCultureInfo( "en-US" );
            manager.validatedVoices.AddRange(
            [
                new VoiceDetails( "Last tested voice", "Female", culture, nameof( Windows.Media ) ),
                new VoiceDetails( "OneCore default", "Female", culture, nameof( Windows.Media ) ),
                new VoiceDetails( "SAPI default", "Male", culture, nameof( System ) ) { hideVoice = true },
                new VoiceDetails( "Unavailable OneCore default", "Female", culture, "Azure",
                    providerProfileId: "web-profile" )
            ] );

            Assert.AreEqual( expected, manager.ResolveDefaultVoice( oneCoreDefault, sapiDefault )?.name );
        }

        [TestMethod]
        public void SystemSpeechSynthesizer_DefaultVoiceSurvivesVoiceSelection ()
        {
            using var synthesizer = new SystemSpeechSynthesizer();
            var configuredDefault = synthesizer.currentVoice;
            var voices = new HashSet<VoiceDetails>();
            synthesizer.Initialize( voices );

            // Simulate selecting another voice for speech, after startup validation.
            var synth = (System.Speech.Synthesis.SpeechSynthesizer) typeof( SystemSpeechSynthesizer )
                .GetField( "synth", BindingFlags.Instance | BindingFlags.NonPublic ).GetValue( synthesizer );
            var otherVoice = voices.FirstOrDefault( v => v.name != configuredDefault );
            if ( otherVoice != null )
            {
                synth.SelectVoice( otherVoice.name );
                Assert.AreEqual( otherVoice.name, synthesizer.currentVoice );
            }

            Assert.AreEqual( configuredDefault, synthesizer.defaultVoice );
        }

        [TestMethod]
        public async Task WindowsMediaSynthesizer_DefaultVoiceSurvivesValidationAsync ()
        {
            var configuredDefault = Windows.Media.SpeechSynthesis.SpeechSynthesizer.DefaultVoice?.DisplayName;
            using var synthesizer = await WindowsMediaSynthesizer.CreateAsync(
                new HashSet<VoiceDetails>(), TestContext.CancellationToken );

            Assert.IsNotNull( synthesizer );
            Assert.AreEqual( configuredDefault, synthesizer.defaultVoice );
        }

        [TestMethod]
        public async Task WindowsMediaSynthesizer_CreateAsync_TreatsInvalidVoiceEnumerationAsUnavailable ()
        {
            var voiceStore = new HashSet<VoiceDetails>();
            var getAllVoices = WindowsMediaSynthesizer.GetAllVoices;
            try
            {
                WindowsMediaSynthesizer.GetAllVoices = () => throw new InvalidCastException( "Test WinRT projection failure." );

                using var synthesizer = await WindowsMediaSynthesizer.CreateAsync( voiceStore, TestContext.CancellationToken );

                Assert.IsNull( synthesizer );
                Assert.IsEmpty( voiceStore );
            }
            finally
            {
                WindowsMediaSynthesizer.GetAllVoices = getAllVoices;
            }
        }

        [TestMethod]
        [DataRow( "Priority 1", "Priority 3", 1, 3, "Priority 1", "Priority 3" )] // Queued in order
        [DataRow( "Priority 3", "Priority 1", 3, 1, "Priority 1", "Priority 3" )] // Queued out of order
        public void TestSpeechPriority(string message1, string message2, int priority1, int priority2, string expectedResult1, string expectedResult2 )
        {
            var speechService = new SpeechService();
            var speech1 = new EddiSpeech(message1, priority: priority1, shipSize: null );
            var speech2 = new EddiSpeech(message2, priority: priority2, shipSize: null );

            if ( speechService.speechQueue is null )
            {
                Assert.Fail();
            }

            speechService.speechQueue.Enqueue(speech1);
            speechService.speechQueue.Enqueue(speech2);

            if ( speechService.speechQueue.TryDequeue( out var result1 ))
            {
                Assert.IsNotNull( result1 );
            }
            else
            {
                Assert.Fail();
            }

            if ( speechService.speechQueue.TryDequeue( out var result2 ))
            {
                Assert.IsNotNull( result2 );
            }
            else
            {
                Assert.Fail();
            }

            Assert.AreEqual( expectedResult1, result1.message);
            Assert.AreEqual( expectedResult2, result2.message);
        }

        [TestMethod]
        public void TestActiveSpeechPriority()
        {
            var speechService = new SpeechService();

            var priority5speech = new EddiSpeech("Priority 5", priority: 5, shipSize: null );
            var priority4speech = new EddiSpeech("Priority 2", priority: 4, shipSize: null );
            var priority2speech = new EddiSpeech("Priority 4", priority: 2, shipSize: null );
            var priority1speech = new EddiSpeech("Priority 1", priority: 1, shipSize: null );
            var priority0speech = new EddiSpeech("Priority 0", priority: 0, shipSize: null );

            // Set up priority 5 speech
            speechService.activeSpeechPriority = priority5speech.priority;
            Assert.AreEqual(5, speechService.activeSpeechPriority );

            // Check that priority 5 speech IS interrupted by priority 4 speech.
            Assert.IsTrue( speechService.checkSpeechInterrupt( priority4speech.priority ) );

            // Set up priority 4 speech
            speechService.activeSpeechPriority = priority4speech.priority;
            Assert.AreEqual(4, speechService.activeSpeechPriority );

            // Check that priority 4 speech IS NOT interrupted by priority 2 speech.
            Assert.IsFalse( speechService.checkSpeechInterrupt( priority2speech.priority ) );

            // Check that priority 4 speech IS interrupted by priority 1 speech.
            Assert.IsTrue( speechService.checkSpeechInterrupt( priority1speech.priority ) );

            // Check that priority 1 speech IS NOT interrupted by priority 1 speech.
            speechService.activeSpeechPriority = priority1speech.priority;
            Assert.IsFalse( speechService.checkSpeechInterrupt( priority1speech.priority ) );

            // Check that priority 1 speech IS interrupted by priority 0 speech.
            Assert.IsTrue( speechService.checkSpeechInterrupt( priority0speech.priority ) );

            // Check that priority 0 speech IS NOT interrupted by priority 0 speech.
            speechService.activeSpeechPriority = priority0speech.priority;
            Assert.IsFalse( speechService.checkSpeechInterrupt( priority0speech.priority ) );
        }

        [TestMethod]
        public void TestClearSpeechQueue()
        {
            var speech = new EddiSpeech("Priority 3", priority: 3, shipSize: null );
            var speechQueue = new SpeechQueue();
            Assert.IsNotNull(speechQueue.priorityQueues.ElementAtOrDefault(speech.priority));

            speechQueue.priorityQueues[speech.priority].Enqueue(speech);
            Assert.HasCount( 1, speechQueue.priorityQueues[ speech.priority ] );

            speechQueue.DequeueAllSpeech();

            Assert.HasCount( 0, speechQueue.priorityQueues[ speech.priority ] );
        }

        [TestMethod]
        public void TestFilterSpeechQueue()
        {
            var speech1 = new EddiSpeech("Jumped", voice: null, priority: 3, eventType: "FSD engaged", shipSize: null, radio: false );
            var speech2 = new EddiSpeech("Refueled", voice: null, priority: 3, eventType: "Ship refueled", shipSize: null, radio: false );
            var speech3 = new EddiSpeech("Scanned", voice: null, priority: 3, eventType: "Body scan", shipSize: null, radio: false );

            var speechQueue = new SpeechQueue();
            Assert.IsNotNull(speechQueue.priorityQueues.ElementAtOrDefault(3));
            speechQueue.priorityQueues[speech1.priority].Enqueue(speech1);
            speechQueue.priorityQueues[speech2.priority].Enqueue(speech2);
            speechQueue.priorityQueues[speech3.priority].Enqueue(speech3);

            Assert.HasCount( 3, speechQueue.priorityQueues[3]);

            speechQueue.DequeueSpeechOfType("Body scan");

            Assert.HasCount( 2, speechQueue.priorityQueues[ 3 ] );
            if (speechQueue.priorityQueues[3].TryDequeue(out var result1))
            {
                Assert.AreEqual("FSD engaged", result1.eventType);
            }
            if (speechQueue.priorityQueues[3].TryDequeue(out var result2))
            {
                Assert.AreEqual("Ship refueled", result2.eventType);
            }
        }

        [TestMethod]
        public void TestPathingString1()
        {
            var pathingString = @"There are [4;5] lights";
            var pathingOptions = new List<string>() {
                 "There are 4 lights"
                ,"There are 5 lights"
            };

            var pathingResults = new HashSet<string>();
            for ( var i = 0; i < 1000; i++)
            {
                var pathedString = VoiceAttackInvokationHandler.SpeechFromScript(pathingString);
                pathingResults.Add(pathedString);
            }

            var expectedHashSet = new HashSet<string>(pathingOptions.Select(CondenseSpaces));
            Assert.IsTrue(pathingResults.SetEquals(expectedHashSet));
        }

        [TestMethod]
        public void TestPathingString2()
        {
            var pathingString = @"There are [4;5;] lights";
            var pathingOptions = new List<string>() {
                 "There are 4 lights"
                ,"There are 5 lights"
                ,"There are  lights"
            };

            var pathingResults = new HashSet<string>();
            for ( var i = 0; i < 1000; i++)
            {
                var pathedString = VoiceAttackInvokationHandler.SpeechFromScript(pathingString);
                pathingResults.Add(pathedString);
            }

            var expectedHashSet = new HashSet<string>(pathingOptions.Select(CondenseSpaces));
            Assert.IsTrue(pathingResults.SetEquals(expectedHashSet));
        }

        [TestMethod]
        public void TestPathingString3()
        {
            var pathingString = @"There [are;might be;could be] [4;5;] lights;It's dark in here;";
            var pathingOptions = new List<string>() {
                 "There are 4 lights"
                ,"There are 5 lights"
                ,"There are  lights"
                ,"There might be 4 lights"
                ,"There might be 5 lights"
                ,"There might be  lights"
                ,"There could be 4 lights"
                ,"There could be 5 lights"
                ,"There could be  lights"
                ,"It's dark in here"
                ,""
            };

            var pathingResults = new HashSet<string>();
            for ( var i = 0; i < 1000; i++)
            {
                var pathedString = VoiceAttackInvokationHandler.SpeechFromScript(pathingString);
                pathingResults.Add(pathedString);
            }

            var expectedHashSet = new HashSet<string>(pathingOptions.Select(CondenseSpaces));
            Assert.IsTrue(pathingResults.SetEquals(expectedHashSet));
        }

        [TestMethod]
        public void TestPathingString4()
        {
            var pathingString = @";;;;;;Seven;;;";
            var pathingOptions = new List<string>() {
                 ""
                ,"Seven"
            };

            var sevenCount = 0;
            var pathingResults = new HashSet<string>();
            for ( var i = 0; i < 10000; i++)
            {
                var pathedString = VoiceAttackInvokationHandler.SpeechFromScript(pathingString);
                pathingResults.Add( pathedString );
                if ( pathedString == "Seven")
                {
                    sevenCount++;
                }
            }

            Assert.IsGreaterThan(750, sevenCount );
            Assert.IsLessThan(1500, sevenCount );

            var expectedHashSet = new HashSet<string>(pathingOptions.Select(CondenseSpaces));
            Assert.IsTrue( pathingResults.SetEquals( expectedHashSet ) );
        }

        [TestMethod]
        public void TestPathingString5()
        {
            var pathingString = @"You leave me [no choice].";
            var pathingOptions = new List<string>() {
                "You leave me no choice."
            };

            var pathingResults = new HashSet<string>();
            for (var i = 0; i < 1000; i++)
            {
                var pathedString = VoiceAttackInvokationHandler.SpeechFromScript(pathingString);
                pathingResults.Add(pathedString);
            }

            Assert.IsTrue(pathingResults.SetEquals(new HashSet<string>(pathingOptions)));
        }

        [TestMethod]
        public void TestPathingString6()
        {
            var pathingString = @"[There can be only one.]";
            var pathingOptions = new List<string>() {
                "There can be only one."
            };

            var pathingResults = new HashSet<string>();
            for (var i = 0; i < 1000; i++)
            {
                var pathedString = VoiceAttackInvokationHandler.SpeechFromScript(pathingString);
                pathingResults.Add(pathedString);
            }

            Assert.IsTrue(pathingResults.SetEquals(new HashSet<string>(pathingOptions)));
        }

        [TestMethod]
        public void TestSectorTranslations()
        {
            Assert.AreEqual("Swoiwns <say-as interpret-as=\"characters\">N</say-as> <say-as interpret-as=\"characters\">Y</say-as> dash <say-as interpret-as=\"characters\">B</say-as> <say-as interpret-as=\"characters\">a</say-as> 95 dash 0", SpeechConversions.GetTranslation("Swoiwns NY-B a95-0"));
            Assert.AreEqual("<say-as interpret-as=\"characters\">P</say-as> <say-as interpret-as=\"characters\">P</say-as> <say-as interpret-as=\"characters\">M</say-as> 5 2 8 7", SpeechConversions.GetTranslation("PPM 5287"));
        }

        [TestMethod]
        public void TestTranslationVesper()
        {
            Assert.AreEqual( "Vesper M 4", SpeechConversions.GetTranslation("VESPER-M4") );
        }

        [ TestMethod ]
        public void TestSpeechQueue_DequeueSpeechOfType ()
        {
            var speechQueue = new SpeechQueue();
            speechQueue.DequeueAllSpeech();
            speechQueue.Enqueue( new EddiSpeech( "Test speech 1", voice: null, priority: 3, eventType: null, shipSize: null, radio: false ) );
            speechQueue.Enqueue( new EddiSpeech( "Test speech 2", voice: null, priority: 4, eventType: "Hull damaged", shipSize: null, radio: false ) );
            speechQueue.Enqueue( new EddiSpeech( "Test speech 3", voice: null, priority: 3, eventType: "Body scanned", shipSize: null, radio: false ) );

            Assert.AreEqual( 3, speechQueue.priorityQueues.SelectMany( q => q ).Count() );
            
            // Only the speech of type "Hull damaged" should be removed, null types and other types should remain in place.
            speechQueue.DequeueSpeechOfType( "Hull damaged" );
            Assert.AreEqual( 2, speechQueue.priorityQueues.SelectMany( q => q ).Count() );
            
            // Verify that the order of remaining speech of the same priority is unchanged.
            var priorityqueues = speechQueue.priorityQueues;
            Assert.IsNotNull( priorityqueues );
            Assert.AreEqual( "Test speech 1", priorityqueues[ 3 ].First().message );
            Assert.AreEqual( "Test speech 3", priorityqueues[ 3 ].Last().message );

            speechQueue.DequeueAllSpeech();
        }

        [TestMethod]
        // Test escaping for invalid ssml.
        [DataRow("<invalid>test</invalid> <invalid withattribute='attribute'>test2</invalid>", "&lt;invalid&gt;test&lt;/invalid&gt; &lt;invalid withattribute='attribute'&gt;test2&lt;/invalid&gt;")]
        // Test escaping for double quotes, single quotes, and <phoneme> ssml commands. XML characters outside of ssml elements are escaped.
        [DataRow(@"<phoneme alphabet=""ipa"" ph=""ʃɪnˈrɑːrtə"">Shinrarta</phoneme> <phoneme alphabet='ipa' ph='ˈdezɦrə'>Dezhra</phoneme> & Co's shop", "<phoneme alphabet=\"ipa\" ph=\"ʃɪnˈrɑːrtə\">Shinrarta</phoneme> <phoneme alphabet='ipa' ph='ˈdezɦrə'>Dezhra</phoneme> &amp; Co&apos;s shop")]
        // Test escaping for <break> elements. XML characters outside of ssml elements are escaped.
        [DataRow(@"<break time=""100ms""/>He said ""Foo"".", "<break time=\"100ms\"/>He said &quot;Foo&quot;.")] 
        // Test escaping for Cereproc unique <usel> and <spurt> elements. Input and output should be equal.
        [DataRow(@"<spurt audio='g0001_004'>cough</spurt> This is a <usel variant=""1"">test</usel> sentence.", @"<spurt audio='g0001_004'>cough</spurt> This is a <usel variant=""1"">test</usel> sentence.")]
        // Test escaping for characters included in the escape sequence ('X' in this case)
        [DataRow(@"Brazilian armada <say-as interpret-as=""characters"">X</say-as>", @"Brazilian armada <say-as interpret-as=""characters"">X</say-as>")]
        public void TestSpeechServiceEscaping(string input, string expectedOutput)
        {
            
            var result = SpeechFormatter.EscapeSSML(input);
            Assert.AreEqual(expectedOutput, result);
        }

        [TestMethod]
        public void TestDisableIPA()
        {
            // Test removal of <phoneme> tags (and only phenome tags) when the user has indicated that they would like to disable phonetic speech
            var line = @"<break time=""100ms""/><phoneme alphabet=""ipa"" ph=""ʃɪnˈrɑːrtə"">Shinrarta</phoneme> <phoneme alphabet='ipa' ph='ˈdezɦrə'>Dezhra</phoneme> & Co's shop";
            var result = SpeechFormatter.DisableIPA(line);
            Assert.AreEqual(@"<break time=""100ms""/>Shinrarta Dezhra & Co's shop", result);
        }

        [ TestMethod ]
        public void TestDefaultPersonalityHasDefaultValues ()
        {
            var defaultPersonality = Personality.Default();
            foreach ( var script in defaultPersonality.Scripts.Values )
            {
                Assert.AreEqual(script.defaultValue, script.Value);
            }
        }

        [TestMethod]
        public void TestPersonalityLocalizedScriptsAreComplete()
        {
            // Make sure that all default scripts in our invariant personality also exist in localized default personalities
            var dirInfo = new DirectoryInfo(AppContext.BaseDirectory);
            var @default = Personality.FromFile(dirInfo?.FullName + "\\eddi.json", true);

            Assert.IsNotNull(@default);
            var missingScripts = new Dictionary<string, List<string>>();
            foreach (var fileInfo in dirInfo.GetFiles().Where(f => f.Name.StartsWith("eddi") && f.Name != "eddi.json"))
            {
                var localizedDefaultPersonality = Personality.FromFile(fileInfo.FullName);

                foreach (var script in @default.Scripts)
                {
                    if (!@localizedDefaultPersonality.Scripts.ContainsKey(script.Key))
                    {
                        // Missing script found
                        if ( !missingScripts.TryGetValue( fileInfo.Name, out var list ) )
                        {
                            // Make sure we've initialized a list to record it
                            list = [];
                            missingScripts[ fileInfo.Name ] = list;
                        }
                        // Record the missing script
                        list.Add( script.Key );
                    }
                }
            }
            Assert.IsEmpty( missingScripts );
        }

        [TestMethod]
        [DataRow(@"   ", "")]
        [DataRow(@"Test <break time=""3s""/>", "Test")]
        [DataRow(@"<break time=""3ms""/> Test", @"<break time=""3ms""/> Test")]
        [DataRow(@"<break time=""3ms""/> <break time=""3ms""/>", "")]
        [DataRow(@"<break time=""3s""/> Test <break time=""3s""/>", @"<break time=""3s""/> Test")]
        public void TestSpeechServiceTrimming(string input, string output)
        {
            Assert.AreEqual(output, SpeechFormatter.TrimSpeech(input));
        }

        [TestMethod]
        [DataRow( "{body.", "body" ) ]
        [DataRow( "{set test to body.", "body" ) ]
        [DataRow( "{set test to body.materials[0].", @"body.materials.<index\>" ) ]
        [DataRow( "{set test to body.materials[0].Category.", @"body.materials.<index\>.Category" ) ]
        [DataRow( "{StationDetails().", "StationDetails()" )]
        public void TestSpeechResponderTextCompletionLookupItem ( string lineTxt, string result )
        {
            Assert.AreEqual(result, TextCompletion.GetLookupItem(lineTxt));
        }

        [TestMethod]
        public void ShutUp_DoesNotCancelSpeechQueueWorker ()
        {
            var speechManager = new SpeechManager( new AudioManager() );
            var speechQueueCts = GetSpeechQueueCts( speechManager );

            Assert.IsFalse(
                speechQueueCts.IsCancellationRequested,
                "Precondition failed: speech queue CTS should not be cancelled before ShutUp()." );

            speechManager.ShutUp();

            Assert.IsFalse(
                speechQueueCts.IsCancellationRequested,
                "ShutUp() should clear queued speech and stop current speech without cancelling the speech queue worker CTS." );
        }

        private static CancellationTokenSource GetSpeechQueueCts ( SpeechManager speechManager )
        {
            var field = typeof( SpeechManager ).GetField(
                "speechQueueCts",
                BindingFlags.Instance | BindingFlags.NonPublic );

            Assert.IsNotNull( field, "Unable to find SpeechManager.speechQueueCts." );

            var value = field.GetValue( speechManager );

            Assert.IsInstanceOfType(
                value,
                typeof( CancellationTokenSource ),
                "SpeechManager.speechQueueCts should be a CancellationTokenSource." );

            return (CancellationTokenSource)value;
        }

        public TestContext TestContext { get; set; }
    }
}
