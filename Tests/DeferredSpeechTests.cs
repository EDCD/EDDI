using EddiConfigService;
using EddiConfigService.Configurations;
using EddiCore;
using EddiEvents;
using EddiScriptResolverService;
using EddiSpeechResponder;
using EddiSpeechService;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace Tests
{
    [TestClass, TestCategory("UnitTests"), DoNotParallelize]
    public class DeferredSpeechTests : TestBase
    {
        private static readonly DateTime Timestamp = new(2026, 10, 22, 20, 33, 0, DateTimeKind.Utc);
        private static readonly string[] Keys = ["immediate", "genera", "report", "count", "speechresponder_quiet", "eddi_context_last_speech"];
        private Dictionary<string, object> savedState;
        private SpeechResponderConfiguration savedConfiguration;
        private string savedPersonality;
        private readonly List<Fixture> fixtures = new();
        public TestContext TestContext { get; set; }

        [TestInitialize]
        public void Initialize ()
        {
            MakeSafe();
            savedState = EDDI.Instance.State.Where(p => Keys.Contains(p.Key)).ToDictionary(p => p.Key, p => p.Value);
            foreach (var key in Keys) { EDDI.Instance.State.Remove(key); }
            savedConfiguration = ConfigService.Instance.speechResponderConfiguration;
            savedPersonality = savedConfiguration.Personality;
        }

        [TestCleanup]
        public void Cleanup ()
        {
            foreach (var fixture in fixtures) { fixture.Service.ShutUp(); fixture.Service.speechQueue.isQueuePaused = fixture.WasPaused; }
            foreach (var key in Keys) { EDDI.Instance.State.Remove(key); }
            foreach (var entry in savedState) { EDDI.Instance.State[entry.Key] = entry.Value; }
            savedConfiguration.Personality = savedPersonality;
            ConfigService.Instance.speechResponderConfiguration = savedConfiguration;
        }

        private static BodyMappedEvent Mapping () => new(Timestamp, "Test body", 123, 3, 6);
        private static SurfaceSignalsEvent Signals () => new(Timestamp.AddSeconds(-1), "Unrelated", 456, "Other body", 99, null, null);

        private sealed class Clock : TimeProvider
        {
            internal DateTimeOffset Now = Timestamp;
            private readonly List<Timer> timers = new();
            public override DateTimeOffset GetUtcNow () => Now;
            public override ITimer CreateTimer(TimerCallback callback, object state, TimeSpan dueTime, TimeSpan period)
            {
                var timer = new Timer(this, callback, state);
                timers.Add(timer); timer.Change(dueTime, period); return timer;
            }
            internal void Advance(int milliseconds)
            {
                Now = Now.AddMilliseconds(milliseconds);
                foreach (var timer in timers.ToArray()) { timer.Fire(); }
            }
            internal int ActiveTimers => timers.Count(t => !t.Disposed);
            private sealed class Timer(Clock clock, TimerCallback callback, object state) : ITimer
            {
                private DateTimeOffset due;
                internal bool Disposed;
                public bool Change(TimeSpan dueTime, TimeSpan period)
                {
                    due = dueTime == Timeout.InfiniteTimeSpan ? DateTimeOffset.MaxValue : clock.Now + dueTime;
                    return !Disposed;
                }
                internal void Fire() { if (!Disposed && due <= clock.Now) { callback(state); } }
                public void Dispose() => Disposed = true;
                public ValueTask DisposeAsync() { Dispose(); return ValueTask.CompletedTask; }
            }
        }

        private sealed class Fixture
        {
            internal readonly Clock Clock = new();
            internal readonly SpeechService Service;
            internal readonly SpeechResponder Responder;
            internal readonly bool WasPaused;
            internal EddiSpeech[] Messages => Service.speechQueue.priorityQueues.SelectMany(q => q).ToArray();
            internal Fixture(SpeechService service = null)
            {
                Service = service ?? new SpeechService();
                WasPaused = Service.speechQueue.isQueuePaused;
                Service.speechQueue.Pause(); // Keep playback out of these responder tests.
                Responder = new SpeechResponder( Service, Clock )
                {
                    CurrentPersonality = new Personality( "Deferred speech test", "", new Dictionary<string, Script>
                    {
                        [ "Trigger" ] = new( "Trigger", null, true, "{SpeakAfter('Report', 'Ready', 200, ['mode': 'nested'])}" ),
                        [ "Ready" ] = new( "Ready", null, true, "{SetState('genera', 'Fresh')}" ),
                        [ "Other" ] = new( "Other", null, true, "" ),
                        [ "Report" ] = new( "Report", null, false, "{SetState('report', cat(event.bodyname, '|', state.genera, '|', args.mode))}" )
                    } )
                };
            }
            internal void Script(string name, string value) => Responder.CurrentPersonality.Scripts[name].Value = value;
            internal Task Say(string name, Event ev = null, bool aloud = false, int? priority = null, string voice = null) =>
                Responder.SayAsync(null, name, ev, priority, voice, aloud);
        }
        private Fixture NewFixture(SpeechService service = null)
        {
            var fixture = new Fixture(service); fixtures.Add(fixture); return fixture;
        }

        [TestMethod]
        public async Task NextNamedCompletionUsesOriginalEventArgsAndFreshStateWithoutContextMatching()
        {
            var f = NewFixture();
            await f.Say("Trigger", Mapping());
            Assert.IsFalse(EDDI.Instance.State.ContainsKey("report"));
            await f.Say("Other", Signals());
            Assert.IsFalse(EDDI.Instance.State.ContainsKey("report"));
            await f.Say("Ready", Signals());
            Assert.AreEqual("Test body|Fresh|nested", EDDI.Instance.State["report"]);
            Assert.AreEqual(0, f.Clock.ActiveTimers);
            Assert.IsEmpty(f.Messages);
        }

        [TestMethod]
        public async Task NestedInvocationMayScheduleButDoesNotReleaseWaits()
        {
            var f = NewFixture();
            f.Script("Other", "{InvokeScript('Trigger')}{InvokeScript('Ready')}");
            await f.Say("Other", Mapping());
            Assert.IsFalse(EDDI.Instance.State.ContainsKey("report"));
            await f.Say("Ready");
            Assert.AreEqual("Test body|Fresh|nested", EDDI.Instance.State["report"]);
        }

        [TestMethod]
        [DataRow(false)]
        [DataRow(true)]
        public async Task SelfWaitRequiresLaterInvocationEvenWithNullOrReusedEvent(bool useEvent)
        {
            var f = NewFixture(); var ev = useEvent ? Mapping() : null;
            f.Script("Trigger", "{SpeakAfter('Report', 'Trigger', 200)}");
            f.Script("Report", "{SetState('count', GetState('count') + 1)}");
            await f.Say("Trigger", ev);
            Assert.IsFalse(EDDI.Instance.State.ContainsKey("count"));
            await f.Say("Trigger", ev);
            Assert.AreEqual(1M, EDDI.Instance.State["count"]);
        }

        [TestMethod]
        [DataRow(199, true)]
        [DataRow(200, false)]
        [DataRow(201, false)]
        public async Task DeadlineCancelsWithoutEvaluationAndLateCompletionCannotResurrect(int elapsed, bool runs)
        {
            var f = NewFixture(); await f.Say("Trigger", Mapping());
            f.Clock.Advance(elapsed);
            Assert.IsFalse(EDDI.Instance.State.ContainsKey("report"));
            Assert.AreEqual(runs ? 1 : 0, f.Clock.ActiveTimers);
            await f.Say("Ready");
            Assert.AreEqual(runs, EDDI.Instance.State.ContainsKey("report"));
        }

        [TestMethod]
        public async Task ReplayNeitherSchedulesNorReleasesRequests()
        {
            var f = NewFixture(); var replay = Mapping(); replay.fromLoad = true;
            await f.Say("Trigger", replay);
            Assert.AreEqual(0, f.Clock.ActiveTimers);
            await f.Say("Trigger", Mapping());
            await f.Say("Ready", replay);
            Assert.IsFalse(EDDI.Instance.State.ContainsKey("report"));
            await f.Say("Ready"); Assert.IsTrue(EDDI.Instance.State.ContainsKey("report"));
        }

        [TestMethod]
        public async Task DeferredScriptsUseOrdinaryQueueOrderingAndInheritPriorityVoiceWhilePlaybackPaused()
        {
            var f = NewFixture();
            f.Script("Trigger", "Trigger.{SpeakAfter('Report', 'Ready', 200)}");
            f.Script("Ready", "Ready."); f.Script("Report", "Report.");
            f.Responder.CurrentPersonality.Scripts["Report"].Priority = 1;
            await f.Service.SayAsync(null, "Earlier.", 4);
            await f.Say("Trigger", Mapping(), true, 4, "Test voice");
            await f.Service.SayAsync(null, "Between.", 4);
            await f.Say("Ready", null, true, 4);
            var expected = new[] { "Earlier.", "Trigger.", "Between.", "Ready.", "Report." };
            CollectionAssert.AreEqual(expected,
                f.Messages.Select(s => s.message).ToArray());
            var deferredSpeech = f.Messages.Last();
            Assert.AreEqual(4, deferredSpeech.priority); Assert.AreEqual("Test voice", deferredSpeech.voice);
            Assert.AreEqual(BodyMappedEvent.NAME, deferredSpeech.eventType);
            Assert.IsTrue(f.Service.speechQueue.isQueuePaused);
            await f.Service.SayAsync(null, "Urgent.", 0);
            Assert.AreEqual("Urgent.", f.Service.speechQueue.priorityQueues[0].Single().message);
        }

        [TestMethod]
        public async Task ShutUpCancelsPendingButAllowsNewRequests()
        {
            var f = NewFixture(); await f.Say("Trigger", Mapping()); f.Service.ShutUp();
            Assert.AreEqual(0, f.Clock.ActiveTimers);
            await f.Say("Ready"); Assert.IsFalse(EDDI.Instance.State.ContainsKey("report"));
            await f.Say("Trigger", Mapping()); await f.Say("Ready");
            Assert.IsTrue(EDDI.Instance.State.ContainsKey("report"));
        }

        [TestMethod]
        public async Task StopSpeakingCanStillProduceNewOrdinarySpeechAndScheduleANewWait()
        {
            var f = NewFixture(SpeechService.Instance);
            await f.Say("Trigger", Mapping());
            f.Script("Other", "{StopSpeaking()}New.{SpeakAfter('Report', 'Ready', 200)}");
            f.Script("Report", "Report.");
            await f.Say("Other", null, true);
            await f.Say("Ready", null, true);
            var expected = new[] { "New.", "Report." };
            CollectionAssert.AreEqual(expected, f.Messages.Select(s => s.message).ToArray());
        }

        [TestMethod]
        public async Task ExplicitVoiceAttackRequestSpeaksItsDeferredResponseWhileQuiet()
        {
            var f = NewFixture();
            EDDI.Instance.State["speechresponder_quiet"] = true;
            f.Script("Trigger", "Immediate.{SpeakAfter('Report', 'Ready', 200)}");
            f.Script("Report", "Requested report.");
            await f.Responder.SayAsync(null, "Trigger", sayOutLoud: true, invokedFromVA: true);
            await f.Say("Ready");
            var expected = new[] { "Immediate.", "Requested report." };
            CollectionAssert.AreEqual(expected, f.Messages.Select(s => s.message).ToArray());
        }

        [TestMethod]
        public async Task DeferredStopSpeakingKeepsReplacementAndNewWaitButCancelsOtherWork()
        {
            var f = NewFixture(SpeechService.Instance);
            f.Script("Trigger", "Old.{SpeakAfter('Report', 'Ready', 200)}{SpeakAfter('Other', 'Ready', 200)}");
            f.Script("Report", "{SpeakAfter('Other', 'Ready', 200)}{StopSpeaking()}Replacement.{SpeakAfter('Other', 'Ready', 200)}");
            f.Script("Other", "Child.");
            await f.Say("Trigger", null, true);
            await f.Say("Ready");
            var expected = new[] { "Replacement." };
            CollectionAssert.AreEqual(expected, f.Messages.Select(s => s.message).ToArray());
            Assert.AreEqual(1, f.Clock.ActiveTimers);
            await f.Say("Ready");
            var expected1 = new[] { "Replacement.", "Child." };
            CollectionAssert.AreEqual(expected1, f.Messages.Select(s => s.message).ToArray());
            Assert.AreEqual(0, f.Clock.ActiveTimers);
        }

        [TestMethod]
        public async Task CrossWaitingDeferredScriptsCannotReleaseEachOtherWithoutLaterOrdinaryInvocations()
        {
            var f = NewFixture();
            f.Script("Trigger", "{SpeakAfter('Report', 'Ready', 200)}{SpeakAfter('Other', 'Report', 200)}");
            // Bound the old buggy cycle so a regression fails without hanging the runner.
            f.Script("Report", "{SetState('count', GetState('count') + 1)}{if GetState('count') < 6: {SpeakAfter('Report', 'Other', 200)}}");
            f.Script("Other", "{SetState('report', 'Other ran')}{SpeakAfter('Other', 'Report', 200)}");
            await f.Say("Trigger");
            await f.Say("Ready");
            Assert.AreEqual(1M, EDDI.Instance.State["count"]);
            Assert.IsFalse(EDDI.Instance.State.ContainsKey("report"));
            await f.Say("Other");
            Assert.AreEqual(2M, EDDI.Instance.State["count"], "The chained wait must still respond to a later ordinary invocation.");
        }

        [TestMethod]
        public async Task ChainedDeferralsNeedSubsequentCompletionAndHaveNoDeferredScriptCeiling()
        {
            var f = NewFixture();
            f.Script("Trigger", string.Concat(Enumerable.Repeat("{SpeakAfter('Report', 'Ready', 200)}", 40)));
            f.Script("Report", "{SetState('count', GetState('count') + 1)}{SpeakAfter('Other', 'Ready', 200)}");
            f.Script("Other", "{SetState('report', 'Child')}");
            await f.Say("Trigger"); await f.Say("Ready");
            Assert.AreEqual(40M, EDDI.Instance.State["count"]);
            Assert.IsFalse(EDDI.Instance.State.ContainsKey("report"));
            await f.Say("Ready"); Assert.AreEqual("Child", EDDI.Instance.State["report"]);
            Assert.AreEqual(0, f.Clock.ActiveTimers);
        }

        // A script definition lets the test stop resolution without adding production hooks.
        private sealed class BlockingScript(ManualResetEventSlim entered, ManualResetEventSlim resume,
            string source = "Report.{SpeakAfter('Other', 'Ready', 200)}") : IScriptDefinition
        {
            public string Name => "Report";
            public string Value { get { entered.Set(); Assert.IsTrue(resume.Wait(TimeSpan.FromSeconds(10))); return source; } }
            public bool Enabled => true;
            public int? Priority => 3;
            public string includes => null;
        }

        [TestMethod]
        public async Task ShutUpDuringEvaluationPreventsOutputAndChainedRequestsReturning()
        {
            var f = NewFixture();
            using var entered = new ManualResetEventSlim(); using var resume = new ManualResetEventSlim();
            ((Dictionary<string, IScriptDefinition>)f.Responder.ScriptResolver.Scripts)["Report"] = new BlockingScript(entered, resume);
            await f.Say("Trigger");
            var completion = Task.Run(() => f.Say("Ready", null, true), TestContext.CancellationToken );
            try
            {
                Assert.IsTrue(entered.Wait(TimeSpan.FromSeconds(5), TestContext.CancellationToken ) );
                f.Service.ShutUp();
            }
            finally { resume.Set(); await completion.WaitAsync(TimeSpan.FromSeconds(5), TestContext.CancellationToken ); }
            await f.Say("Ready");
            Assert.IsEmpty(f.Messages); Assert.AreEqual(0, f.Clock.ActiveTimers);
        }

        [TestMethod]
        [DataRow(false)]
        [DataRow(true)]
        public async Task ExternalCancellationStillCancelsADeferredScriptAfterItsOwnStopSpeaking(bool reset)
        {
            var f = NewFixture(SpeechService.Instance);
            using var entered = new ManualResetEventSlim(); using var resume = new ManualResetEventSlim();
            f.Script("Report", "{StopSpeaking()}{InvokeScript('Block')}Replacement.{SpeakAfter('Other', 'Ready', 200)}");
            f.Script("Other", "Child.");
            ((Dictionary<string, IScriptDefinition>)f.Responder.ScriptResolver.Scripts)["Block"] = new BlockingScript(entered, resume, "");
            await f.Say("Trigger", null, true);
            var completion = Task.Run(() => f.Say("Ready"), TestContext.CancellationToken );
            try
            {
                Assert.IsTrue(entered.Wait(TimeSpan.FromSeconds(5), TestContext.CancellationToken ) );
                if (reset) { f.Responder.CurrentPersonality = f.Responder.CurrentPersonality; }
                else { f.Service.ShutUp(); }
            }
            finally { resume.Set(); await completion.WaitAsync(TimeSpan.FromSeconds(5), TestContext.CancellationToken ); }
            await f.Say("Ready");
            Assert.IsEmpty(f.Messages); Assert.AreEqual(0, f.Clock.ActiveTimers);
        }

        [TestMethod]
        public async Task TimelyCompletionReleasesAllMatchesOnceEvenIfEvaluationCrossesDeadline()
        {
            var f = NewFixture();
            using var entered = new ManualResetEventSlim(); using var resume = new ManualResetEventSlim();
            f.Script("Trigger", "{SpeakAfter('Report', 'Ready', 200)}{SpeakAfter('Other', 'Ready', 200)}");
            f.Script("Other", "{SetState('count', GetState('count') + 1)}");
            ((Dictionary<string, IScriptDefinition>)f.Responder.ScriptResolver.Scripts)["Report"] = new BlockingScript(entered, resume);
            await f.Say("Trigger");
            var completion = Task.Run(() => f.Say("Ready"), TestContext.CancellationToken );
            try
            {
                Assert.IsTrue(entered.Wait(TimeSpan.FromSeconds(5), TestContext.CancellationToken ) );
                f.Clock.Advance(201);
                await f.Say("Ready"); // Ready entries cannot be claimed a second time.
                Assert.IsFalse(EDDI.Instance.State.ContainsKey("count"));
            }
            finally { resume.Set(); await completion.WaitAsync(TimeSpan.FromSeconds(5), TestContext.CancellationToken ); }
            Assert.AreEqual(1M, EDDI.Instance.State["count"]);
        }

        [TestMethod]
        public async Task PersonalityChangeCancelsPendingRequests()
        {
            var f = NewFixture(); await f.Say("Trigger", Mapping());
            f.Responder.CurrentPersonality = f.Responder.CurrentPersonality.Copy("Replacement", "");
            await f.Say("Ready");
            Assert.IsFalse(EDDI.Instance.State.ContainsKey("report")); Assert.AreEqual(0, f.Clock.ActiveTimers);
        }

        [TestMethod]
        public async Task VoiceAttackDisableCancelsPendingEvenIfReenabledBeforeCompletion()
        {
            var f = NewFixture(SpeechService.Instance);
            await f.Say("Trigger", Mapping());
            EddiVoiceAttackResponder.VoiceAttackInvokationHandler.HandleInvokedCommand("disablespeechresponder");
            EddiVoiceAttackResponder.VoiceAttackInvokationHandler.HandleInvokedCommand("enablespeechresponder");
            await f.Say("Ready");
            Assert.IsFalse(EDDI.Instance.State.ContainsKey("report"));
            Assert.AreEqual(0, f.Clock.ActiveTimers);
        }

        [TestMethod]
        [DataRow("stop")]
        [DataRow("reload")]
        [DataRow("session")]
        public async Task LifecycleResetCancelsPending(string reset)
        {
            var f = NewFixture(); await f.Say("Trigger", Mapping());
            if (reset == "stop") { f.Responder.Stop(); }
            else if (reset == "reload") { f.Responder.Reload(); }
            else { await f.Responder.HandleAsync(new CommanderLoadingEvent(Timestamp, "Test", "F0000") { fromLoad = true }); }
            await f.Say("Ready");
            Assert.IsFalse(EDDI.Instance.State.ContainsKey("report"));
            Assert.AreEqual(0, f.Clock.ActiveTimers);
        }

        [TestMethod]
        public async Task LocationChangesDoNotCancelPendingOrPreventNamedCompletion()
        {
            var f = NewFixture();
            f.Responder.CurrentPersonality.Scripts[LocationEvent.NAME] = new(LocationEvent.NAME, null, true, "");
            f.Script("Trigger", "{SpeakAfter('Report', 'Location', 200)}");
            // Rebuild the resolver after adding the script.
            f.Responder.CurrentPersonality = f.Responder.CurrentPersonality;
            await f.Say("Trigger", Mapping());
            var location = EddiJournalMonitor.JournalMonitor.ParseJournalEntry(LocationEvent.SAMPLE);
            await f.Responder.HandleAsync(location.OfType<LocationEvent>().Single());
            Assert.IsTrue(EDDI.Instance.State.ContainsKey("report"));
        }

        [TestMethod]
        [DataRow("report", "ready")]
        [DataRow("  rEpOrT  ", "  ReAdY  ")]
        [DataRow("\tReport\t", "\tReady\t")]
        public void ScriptNameArgumentsIgnoreCaseAndTrimWhitespace(string scriptToSpeak, string scriptToWaitFor)
        {
            var scripts = new Dictionary<string, Script>
            {
                ["Report"] = new("Report", null, false, ""),
                ["Ready"] = new("Ready", null, true, ""),
                ["Test"] = new("Test", null, false, $"{{SpeakAfter('{scriptToSpeak}', '{scriptToWaitFor}', 200)}}")
            };
            DeferredSpeechRequest request = null;
            new ScriptResolver(scripts).resolveFromName("Test", new(), true, r => request = r);
            Assert.IsNotNull(request);
            Assert.AreEqual("Report", request.ScriptName);
            Assert.AreEqual("Ready", request.WaitForScript);
        }

        [TestMethod]
        public async Task NormalizedScriptNamesRenderAfterTheNamedCompletionAndPreserveArgs()
        {
            var f = NewFixture();
            f.Script("Trigger", "{SpeakAfter('  rEpOrT  ', '  rEaDy  ', 200, ['mode': '  Keep Case  '])}");
            f.Script("Report", "{SetState('report', args.mode)}Deferred.");
            await f.Say("Trigger", null, true);
            Assert.IsEmpty(f.Messages);
            await f.Say("Ready");
            Assert.AreEqual("Deferred.", f.Messages.Single().message);
            Assert.AreEqual("  Keep Case  ", EDDI.Instance.State["report"]);
        }

        [TestMethod]
        public void ExactScriptNameTakesPrecedenceWhenNamesDifferOnlyByCase()
        {
            var scripts = new Dictionary<string, Script>
            {
                ["REPORT"] = new("REPORT", null, false, ""),
                ["Report"] = new("Report", null, false, ""),
                ["READY"] = new("READY", null, true, ""),
                ["Ready"] = new("Ready", null, true, ""),
                ["Test"] = new("Test", null, false, "{SpeakAfter(' Report ', ' Ready ', 200)}")
            };
            DeferredSpeechRequest request = null;
            new ScriptResolver(scripts).resolveFromName("Test", new(), true, r => request = r);
            Assert.IsNotNull(request);
            Assert.AreEqual("Report", request.ScriptName);
            Assert.AreEqual("Ready", request.WaitForScript);
        }

        [TestMethod]
        public void FunctionRequiresAnAwaitedScriptAndPositiveWaitInTheNewArgumentOrder ()
        {
            var scripts = new Dictionary<string, Script>
            {
                ["Report"] = new("Report", null, false, "Report"), ["Ready"] = new("Ready", null, true, ""),
                ["Test"] = new("Test", null, false, "")
            };
            var resolver = new ScriptResolver(scripts);
            foreach (var expression in new[] { "SpeakAfter('Report', 200)", "SpeakAfter('Report', 200, 'Ready')",
                "SpeakAfter('Missing', 'Ready', 200)", "SpeakAfter('Report', '', 200)", "SpeakAfter('Report', ' ', 200)",
                "SpeakAfter('Report', 'Missing', 200)", "SpeakAfter('Report', 3, 200)", "SpeakAfter('Report', 'Ready', 0)",
                "SpeakAfter('Report', 'Ready', -1)", "SpeakAfter('Report', 'Ready', 30001)", "SpeakAfter('Report', 'Ready', 0.5)",
                "SpeakAfter('Report', 'Ready', '200')", "SpeakAfter('Report', 'Ready', 200, 3)" })
            {
                scripts["Test"].Value = "{" + expression + "}"; var called = false;
                var output = resolver.resolveFromName("Test", new(), true, _ => called = true);
                // Cottle rejects incorrect arity without invoking the native function.
                if (expression != "SpeakAfter('Report', 200)")
                {
                    Assert.IsTrue( output?.Contains("error", StringComparison.OrdinalIgnoreCase),
                        expression + ": " + output);
                }
                Assert.IsFalse(called, expression);
            }
            scripts["Test"].Value = "{SpeakAfter('Report', 'Ready', 200, ['mode': 'test'])}";
            DeferredSpeechRequest request = null;
            resolver.resolveFromName("Test", new(), true, r => request = r);
            Assert.IsNotNull(request); Assert.AreEqual("Ready", request.WaitForScript); Assert.AreEqual(200, request.MaximumWaitMs);
            Assert.AreEqual("test", request.Args.Fields.First().Value.AsString);
            Assert.Contains( "only available", resolver.resolveFromName("Test", new(), true));
        }
    }
}
