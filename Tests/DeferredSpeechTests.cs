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
                        [ "Trigger" ] = new( "Trigger", null, true, "{SpeakAfter('Ready', 200, 'Report', void, ['mode': 'nested'])}" ),
                        [ "Ready" ] = new( "Ready", null, true, "{SetState('genera', 'Fresh')}" ),
                        [ "Other" ] = new( "Other", null, true, "" ),
                        [ "Report" ] = new( "Report", null, false, "{SetState('report', cat(event.bodyname, '|', state.genera, '|', args.mode))}" )
                    } )
                };
            }
            internal void Script(string name, string value) => Responder.CurrentPersonality.Scripts[name].Value = value;
            internal Task Say(string name, Event ev = null, bool aloud = false, int? priority = null, string voice = null) =>
                Responder.SayAsync(null, name, ev, priority, voice, aloud);
            internal Task Flush() => Say("__deferred_test_barrier__");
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
            f.Script("Trigger", "{SpeakAfter('Trigger', 200, 'Report', void)}");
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
            f.Script("Trigger", "Trigger.{SpeakAfter('Ready', 200, 'Report', void)}");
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
            f.Script("Other", "{StopSpeaking()}New.{SpeakAfter('Ready', 200, 'Report', void)}");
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
            f.Script("Trigger", "Immediate.{SpeakAfter('Ready', 200, 'Report', void)}");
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
            f.Script("Trigger", "Old.{SpeakAfter('Ready', 200, 'Report', void)}{SpeakAfter('Ready', 200, 'Other', void)}");
            f.Script("Report", "{SpeakAfter('Ready', 200, 'Other', void)}{StopSpeaking()}Replacement.{SpeakAfter('Ready', 200, 'Other', void)}");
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
            f.Script("Trigger", "{SpeakAfter('Ready', 200, 'Report', void)}{SpeakAfter('Report', 200, 'Other', void)}");
            // Bound the old buggy cycle so a regression fails without hanging the runner.
            f.Script("Report", "{SetState('count', GetState('count') + 1)}{if GetState('count') < 6: {SpeakAfter('Other', 200, 'Report', void)}}");
            f.Script("Other", "{SetState('report', 'Other ran')}{SpeakAfter('Report', 200, 'Other', void)}");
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
            f.Script("Trigger", string.Concat(Enumerable.Repeat("{SpeakAfter('Ready', 200, 'Report', void)}", 40)));
            f.Script("Report", "{SetState('count', GetState('count') + 1)}{SpeakAfter('Ready', 200, 'Other', void)}");
            f.Script("Other", "{SetState('report', 'Child')}");
            await f.Say("Trigger"); await f.Say("Ready");
            Assert.AreEqual(40M, EDDI.Instance.State["count"]);
            Assert.IsFalse(EDDI.Instance.State.ContainsKey("report"));
            await f.Say("Ready"); Assert.AreEqual("Child", EDDI.Instance.State["report"]);
            Assert.AreEqual(0, f.Clock.ActiveTimers);
        }

        // A script definition lets the test stop resolution without adding production hooks.
        private sealed class BlockingScript(ManualResetEventSlim entered, ManualResetEventSlim resume,
            string source = "Report.{SpeakAfter('Ready', 200, 'Other', void)}") : IScriptDefinition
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
            f.Script("Report", "{StopSpeaking()}{InvokeScript('Block')}Replacement.{SpeakAfter('Ready', 200, 'Other', void)}");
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
            f.Script("Trigger", "{SpeakAfter('Ready', 200, 'Report', void)}{SpeakAfter('Ready', 200, 'Other', void)}");
            f.Script("Other", "{SetState('count', GetState('count') + 1)}");
            ((Dictionary<string, IScriptDefinition>)f.Responder.ScriptResolver.Scripts)["Report"] = new BlockingScript(entered, resume, "Report.");
            await f.Say("Trigger");
            var completion = Task.Run(() => f.Say("Ready"), TestContext.CancellationToken );
            Task duplicate = null;
            try
            {
                Assert.IsTrue(entered.Wait(TimeSpan.FromSeconds(5), TestContext.CancellationToken ) );
                f.Clock.Advance(201);
                duplicate = f.Say("Ready"); // Ordinary invocations wait for the current evaluation.
                Assert.IsFalse(duplicate.IsCompleted);
                Assert.IsFalse(EDDI.Instance.State.ContainsKey("count"));
            }
            finally
            {
                resume.Set(); await completion.WaitAsync(TimeSpan.FromSeconds(5), TestContext.CancellationToken);
                if (duplicate != null) { await duplicate.WaitAsync(TimeSpan.FromSeconds(5), TestContext.CancellationToken); }
            }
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
            f.Script("Trigger", "{SpeakAfter('Location', 200, 'Report', void)}");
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
                ["Test"] = new("Test", null, false, $"{{SpeakAfter('{scriptToWaitFor}', 200, '{scriptToSpeak}', void)}}")
            };
            DeferredSpeechRequest request = null;
            new ScriptResolver(scripts).resolveFromName("Test", new(), true, r => request = r);
            Assert.IsNotNull(request);
            Assert.AreEqual("Report", request.ScriptIfTriggered);
            Assert.AreEqual("Ready", request.TriggerScript);
        }

        [TestMethod]
        public async Task NormalizedScriptNamesRenderAfterTheNamedCompletionAndPreserveArgs()
        {
            var f = NewFixture();
            f.Script("Trigger", "{SpeakAfter('  rEaDy  ', 200, '  rEpOrT  ', void, ['mode': '  Keep Case  '])}");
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
                ["Test"] = new("Test", null, false, "{SpeakAfter(' Ready ', 200, ' Report ', void)}")
            };
            DeferredSpeechRequest request = null;
            new ScriptResolver(scripts).resolveFromName("Test", new(), true, r => request = r);
            Assert.IsNotNull(request);
            Assert.AreEqual("Report", request.ScriptIfTriggered);
            Assert.AreEqual("Ready", request.TriggerScript);
        }

        [TestMethod]
        [DataRow("void")]
        [DataRow("''")]
        [DataRow("' \t '")]
        public async Task EmptyTimeoutScriptCancelsSilently(string timeoutScript)
        {
            var f = NewFixture();
            f.Script("Trigger", "{SpeakAfter('Ready', 200, 'Report', " + timeoutScript + ")}");
            await f.Say("Trigger", Mapping());
            Assert.AreEqual(1, f.Clock.ActiveTimers, "An empty timeout script must be accepted as a valid wait.");
            f.Clock.Advance(200);
            await f.Flush();
            await f.Say("Ready");
            Assert.IsFalse(EDDI.Instance.State.ContainsKey("report"));
            Assert.AreEqual(0, f.Clock.ActiveTimers);
        }

        [TestMethod]
        [DataRow(true)]
        [DataRow(false)]
        public async Task ExactlyOneOutcomeRunsAndLateSignalsCannotChangeIt(bool triggered)
        {
            var f = NewFixture();
            f.Script("Trigger", "{SpeakAfter('Ready', 200, 'Report', 'Other')}");
            f.Script("Report", "{SetState('count', GetState('count') + 1)}Triggered.");
            f.Script("Other", "{SetState('count', GetState('count') + 1)}Timeout.");
            await f.Say("Trigger", null, true);
            f.Clock.Advance(triggered ? 199 : 200);
            if (triggered) { await f.Say("Ready"); }
            await f.Flush();
            f.Clock.Advance(1000);
            await f.Say("Ready");
            await f.Flush();
            Assert.AreEqual(triggered ? "Triggered." : "Timeout.", f.Messages.Single().message);
            Assert.AreEqual(1M, EDDI.Instance.State["count"]);
            Assert.AreEqual(0, f.Clock.ActiveTimers);
        }

        [TestMethod]
        public async Task TimeoutStartsEvaluationWithoutAnyFurtherInvocations()
        {
            var f = NewFixture();
            using var entered = new ManualResetEventSlim(); using var resume = new ManualResetEventSlim(true);
            f.Script("Trigger", "{SpeakAfter('Ready', 200, 'Report', 'Other')}");
            ((Dictionary<string, IScriptDefinition>)f.Responder.ScriptResolver.Scripts)["Other"] =
                new BlockingScript(entered, resume, "Timeout.");
            await f.Say("Trigger", null, true);
            f.Clock.Advance(200);
            Assert.IsTrue(entered.Wait(TimeSpan.FromSeconds(5), TestContext.CancellationToken));
            await f.Flush();
            Assert.AreEqual("Timeout.", f.Messages.Single().message);
        }

        [TestMethod]
        [DataRow(200)]
        [DataRow(201)]
        public async Task ExpiredCompletionSelectsTimeoutEvenBeforeTimerCallback(int elapsed)
        {
            var f = NewFixture();
            f.Script("Trigger", "{SpeakAfter('Ready', 200, 'Report', 'Other')}");
            f.Script("Report", "Triggered."); f.Script("Other", "Timeout.");
            await f.Say("Trigger", null, true);
            f.Clock.Now = f.Clock.Now.AddMilliseconds(elapsed); // Deliberately leave the timer unfired.
            await f.Say("Ready");
            f.Clock.Advance(1000);
            await f.Flush();
            Assert.AreEqual("Timeout.", f.Messages.Single().message);
            Assert.AreEqual(0, f.Clock.ActiveTimers);
        }

        [TestMethod]
        public async Task ConcurrentDeadlineCompletionAndTimerDispatchOnlyOneOutcome()
        {
            var f = NewFixture();
            f.Script("Trigger", "{SpeakAfter('Ready', 200, 'Report', 'Other')}");
            f.Script("Report", "{SetState('count', GetState('count') + 1)}Triggered.");
            f.Script("Other", "{SetState('count', GetState('count') + 1)}Timeout.");
            await f.Say("Trigger", null, true);
            f.Clock.Now = f.Clock.Now.AddMilliseconds(200);
            await Task.WhenAll(Task.Run(() => f.Clock.Advance(0), TestContext.CancellationToken),
                Task.Run(() => f.Say("Ready"), TestContext.CancellationToken));
            await f.Flush();
            Assert.AreEqual("Timeout.", f.Messages.Single().message);
            Assert.AreEqual(1M, EDDI.Instance.State["count"]);
        }

        [TestMethod]
        public async Task TimeoutWaitsForSchedulingSpeechAndInheritsContextArgumentsVoiceAndPriority()
        {
            var f = NewFixture();
            using var entered = new ManualResetEventSlim(); using var resume = new ManualResetEventSlim();
            f.Script("Trigger", "{SpeakAfter('Ready', 200, 'Report', 'Other', ['mode': 'fallback'])}{InvokeScript('Block')}Trigger.");
            f.Script("Other", "{SetState('report', cat(event.bodyname, '|', state.genera, '|', args.mode))}Timeout.");
            ((Dictionary<string, IScriptDefinition>)f.Responder.ScriptResolver.Scripts)["Block"] = new BlockingScript(entered, resume, "");
            var scheduling = Task.Run(() => f.Say("Trigger", Mapping(), true, 4, "Test voice"), TestContext.CancellationToken);
            try
            {
                Assert.IsTrue(entered.Wait(TimeSpan.FromSeconds(5), TestContext.CancellationToken));
                EDDI.Instance.State["genera"] = "Fresh";
                f.Clock.Advance(200);
                Assert.IsEmpty(f.Messages);
                Assert.IsFalse(EDDI.Instance.State.ContainsKey("report"));
            }
            finally { resume.Set(); await scheduling.WaitAsync(TimeSpan.FromSeconds(5), TestContext.CancellationToken); }
            await f.Flush();
            var expected = new[] { "Trigger.", "Timeout." };
            CollectionAssert.AreEqual(expected, f.Messages.Select(s => s.message).ToArray());
            Assert.AreEqual("Test body|Fresh|fallback", EDDI.Instance.State["report"]);
            var speech = f.Messages.Last();
            Assert.AreEqual(4, speech.priority); Assert.AreEqual("Test voice", speech.voice);
            Assert.AreEqual(BodyMappedEvent.NAME, speech.eventType);
        }

        [TestMethod]
        [DataRow("clear")]
        [DataRow("personality")]
        [DataRow("reload")]
        [DataRow("stop")]
        [DataRow("session")]
        [DataRow("disable")]
        public async Task CancellationWhileTimeoutWaitsForExecutionPreventsEvaluation(string cancellation)
        {
            var f = NewFixture(SpeechService.Instance);
            using var entered = new ManualResetEventSlim(); using var resume = new ManualResetEventSlim();
            f.Script("Trigger", "{SpeakAfter('Ready', 200, 'Report', 'Other')}");
            f.Script("Other", "{SetState('report', 'Should not run')}Timeout.");
            ((Dictionary<string, IScriptDefinition>)f.Responder.ScriptResolver.Scripts)["Block"] = new BlockingScript(entered, resume, "");
            await f.Say("Trigger", null, true);
            var blocking = Task.Run(() => f.Say("Block"), TestContext.CancellationToken);
            try
            {
                Assert.IsTrue(entered.Wait(TimeSpan.FromSeconds(5), TestContext.CancellationToken));
                f.Clock.Advance(200);
                switch (cancellation)
                {
                    case "clear": f.Service.ShutUp(); break;
                    case "personality": f.Responder.CurrentPersonality = f.Responder.CurrentPersonality; break;
                    case "reload": f.Responder.Reload(); break;
                    case "stop": f.Responder.Stop(); break;
                    case "session": await f.Responder.HandleAsync(new CommanderLoadingEvent(Timestamp, "Test", "F0000") { fromLoad = true }); break;
                    case "disable": EddiVoiceAttackResponder.VoiceAttackInvokationHandler.HandleInvokedCommand("disablespeechresponder"); break;
                }
            }
            finally { resume.Set(); await blocking.WaitAsync(TimeSpan.FromSeconds(5), TestContext.CancellationToken); }
            await f.Flush();
            f.Clock.Advance(1000);
            await f.Flush();
            Assert.IsFalse(EDDI.Instance.State.ContainsKey("report"));
            Assert.IsEmpty(f.Messages); Assert.AreEqual(0, f.Clock.ActiveTimers);
        }

        [TestMethod]
        [DataRow(false, false)]
        [DataRow(false, true)]
        [DataRow(true, false)]
        [DataRow(true, true)]
        public async Task ClearCancelsQueuedOrdinaryInvocationsButAcceptsNewRequests(bool timeoutIsBlocking, bool disable)
        {
            var f = NewFixture(SpeechService.Instance);
            using var entered = new ManualResetEventSlim(); using var resume = new ManualResetEventSlim();
            f.Responder.CurrentPersonality.Scripts[BodyMappedEvent.NAME] = new(BodyMappedEvent.NAME, null, true,
                "{SetState('immediate', 'Stale event ran')}Stale event.{SpeakAfter('Ready', 200, 'Report', 'Other')}");
            f.Responder.CurrentPersonality.Scripts["Queued"] = new("Queued", null, false,
                "{SetState('count', GetState('count') + 1)}Stale request.");
            f.Responder.CurrentPersonality = f.Responder.CurrentPersonality;
            f.Script("Ready", "Fresh request.");
            if (timeoutIsBlocking) { f.Script("Trigger", "{SpeakAfter('Ready', 200, 'Report', 'Other')}"); }
            ((Dictionary<string, IScriptDefinition>)f.Responder.ScriptResolver.Scripts)["Other"] = new BlockingScript(entered, resume, "");
            Task blocking = null; Task waitingEvent = null; Task waitingRequest = null; Task freshRequest = null;
            try
            {
                if (timeoutIsBlocking) { await f.Say("Trigger"); f.Clock.Advance(200); }
                else { blocking = Task.Run(() => f.Say("Other"), TestContext.CancellationToken); }
                Assert.IsTrue(entered.Wait(TimeSpan.FromSeconds(5), TestContext.CancellationToken));
                waitingEvent = f.Responder.HandleAsync(Mapping());
                waitingRequest = f.Responder.SayAsync(null, "Queued", sayOutLoud: true, invokedFromVA: true);
                Assert.IsFalse(waitingEvent.IsCompleted); Assert.IsFalse(waitingRequest.IsCompleted);
                if (disable) { EddiVoiceAttackResponder.VoiceAttackInvokationHandler.HandleInvokedCommand("disablespeechresponder"); }
                else { f.Service.ShutUp(); }
                freshRequest = f.Responder.SayAsync(null, "Ready", sayOutLoud: true, invokedFromVA: true);
            }
            finally
            {
                resume.Set();
                foreach (var task in new[] { blocking, waitingEvent, waitingRequest, freshRequest }.Where(t => t != null))
                {
                    await task.WaitAsync(TimeSpan.FromSeconds(5), TestContext.CancellationToken);
                }
                await f.Flush();
            }
            f.Clock.Advance(1000); await f.Flush();
            Assert.IsFalse(EDDI.Instance.State.ContainsKey("immediate"), "Pre-clear event speech must not evaluate.");
            Assert.IsFalse(EDDI.Instance.State.ContainsKey("count"), "Pre-clear explicit requests must not evaluate.");
            Assert.AreEqual("Fresh request.", f.Messages.Single().message);
            Assert.AreEqual(0, f.Clock.ActiveTimers);
        }

        [TestMethod]
        [DataRow(false)]
        [DataRow(true)]
        public async Task SelfStopCancelsOlderWaitersButKeepsItsReplacementAndNewDeferrals(bool timeoutIsBlocking)
        {
            var f = NewFixture(SpeechService.Instance);
            using var entered = new ManualResetEventSlim(); using var resume = new ManualResetEventSlim();
            f.Script("Trigger", "{SetState('immediate', 'Stale request ran')}Stale.");
            f.Script("Report", "Child.");
            if (timeoutIsBlocking)
            {
                f.Responder.CurrentPersonality.Scripts["Schedule"] = new("Schedule", null, false,
                    "{SpeakAfter('Ready', 200, 'Report', 'Other')}");
                f.Responder.CurrentPersonality = f.Responder.CurrentPersonality;
            }
            ((Dictionary<string, IScriptDefinition>)f.Responder.ScriptResolver.Scripts)["Other"] = new BlockingScript(entered, resume,
                "{StopSpeaking()}Replacement.{SpeakAfter('Ready', 200, 'Report')}");
            Task blocking = null; Task waiting = null;
            try
            {
                if (timeoutIsBlocking) { await f.Say("Schedule", null, true); f.Clock.Advance(200); }
                else { blocking = Task.Run(() => f.Say("Other", null, true), TestContext.CancellationToken); }
                Assert.IsTrue(entered.Wait(TimeSpan.FromSeconds(5), TestContext.CancellationToken));
                waiting = f.Say("Trigger", null, true);
                Assert.IsFalse(waiting.IsCompleted);
            }
            finally
            {
                resume.Set();
                if (blocking != null) { await blocking.WaitAsync(TimeSpan.FromSeconds(5), TestContext.CancellationToken); }
                if (waiting != null) { await waiting.WaitAsync(TimeSpan.FromSeconds(5), TestContext.CancellationToken); }
                await f.Flush();
            }
            Assert.IsFalse(EDDI.Instance.State.ContainsKey("immediate"));
            Assert.AreEqual("Replacement.", f.Messages.Single().message);
            Assert.AreEqual(1, f.Clock.ActiveTimers);
            await f.Say("Ready");
            var expected = new[] { "Replacement.", "Child." };
            CollectionAssert.AreEqual(expected, f.Messages.Select(s => s.message).ToArray());
            Assert.AreEqual(0, f.Clock.ActiveTimers);
        }

        [TestMethod]
        public async Task LifecycleResetAlsoInvalidatesOrdinaryInvocationsWaitingForExecution()
        {
            var f = NewFixture();
            using var entered = new ManualResetEventSlim(); using var resume = new ManualResetEventSlim();
            ((Dictionary<string, IScriptDefinition>)f.Responder.ScriptResolver.Scripts)["Block"] = new BlockingScript(entered, resume, "");
            var blocking = Task.Run(() => f.Say("Block"), TestContext.CancellationToken);
            Task waiting = null;
            try
            {
                Assert.IsTrue(entered.Wait(TimeSpan.FromSeconds(5), TestContext.CancellationToken));
                waiting = f.Say("Trigger");
                Assert.IsFalse(waiting.IsCompleted);
                f.Responder.CurrentPersonality = f.Responder.CurrentPersonality;
            }
            finally
            {
                resume.Set(); await blocking.WaitAsync(TimeSpan.FromSeconds(5), TestContext.CancellationToken);
                if (waiting != null) { await waiting.WaitAsync(TimeSpan.FromSeconds(5), TestContext.CancellationToken); }
            }
            Assert.AreEqual(0, f.Clock.ActiveTimers);
        }

        [TestMethod]
        public async Task TimeoutScriptCanChainButDoesNotReleaseOtherWaits()
        {
            var f = NewFixture();
            f.Script("Trigger", "{SpeakAfter('Ready', 200, 'Report', 'Other')}{SpeakAfter('Other', 30000, 'Report', void)}");
            f.Script("Other", "{SetState('count', GetState('count') + 1)}{SpeakAfter('Ready', 200, 'Report', void)}");
            f.Script("Report", "{SetState('report', 'Child')}");
            await f.Say("Trigger");
            f.Clock.Advance(200); await f.Flush();
            Assert.AreEqual(1M, EDDI.Instance.State["count"]);
            Assert.IsFalse(EDDI.Instance.State.ContainsKey("report"));
            await f.Say("Ready");
            Assert.AreEqual("Child", EDDI.Instance.State["report"]);
            Assert.AreEqual(1, f.Clock.ActiveTimers, "Only the wait for an ordinary Other invocation remains.");
        }

        [TestMethod]
        public async Task TimeoutStopSpeakingKeepsReplacementAndNewWait()
        {
            var f = NewFixture(SpeechService.Instance);
            f.Script("Trigger", "Old.{SpeakAfter('Ready', 200, 'Report', 'Other')}");
            f.Script("Other", "{StopSpeaking()}Timeout replacement.{SpeakAfter('Ready', 200, 'Report', void)}");
            f.Script("Report", "Child.");
            await f.Say("Trigger", null, true);
            f.Clock.Advance(200); await f.Flush();
            Assert.AreEqual("Timeout replacement.", f.Messages.Single().message);
            await f.Say("Ready");
            var expected = new[] { "Timeout replacement.", "Child." };
            CollectionAssert.AreEqual(expected, f.Messages.Select(s => s.message).ToArray());
        }

        [TestMethod]
        public async Task ExternalClearDuringTimeoutRenderingStillCancelsItsReplacementAndChild()
        {
            var f = NewFixture(SpeechService.Instance);
            using var entered = new ManualResetEventSlim(); using var resume = new ManualResetEventSlim();
            f.Script("Trigger", "{SpeakAfter('Ready', 200, 'Report', 'Other')}");
            f.Script("Other", "{StopSpeaking()}{InvokeScript('Block')}Timeout.{SpeakAfter('Ready', 200, 'Report', void)}");
            ((Dictionary<string, IScriptDefinition>)f.Responder.ScriptResolver.Scripts)["Block"] = new BlockingScript(entered, resume, "");
            await f.Say("Trigger", null, true);
            try
            {
                f.Clock.Advance(200);
                Assert.IsTrue(entered.Wait(TimeSpan.FromSeconds(5), TestContext.CancellationToken));
                f.Service.ShutUp();
            }
            finally { resume.Set(); await f.Flush(); }
            await f.Say("Ready");
            Assert.IsEmpty(f.Messages); Assert.AreEqual(0, f.Clock.ActiveTimers);
        }

        [TestMethod]
        [DataRow(true)]
        [DataRow(false)]
        public async Task OmittedTimeoutScriptRegistersAWaitAndCancelsSilentlyOnExpiry(bool triggered)
        {
            var f = NewFixture();
            f.Script("Trigger", "{SpeakAfter('Ready', 200, 'Report')}");
            f.Script("Report", "{SetState('report', 'Ran')}");
            await f.Say("Trigger");
            Assert.AreEqual(1, f.Clock.ActiveTimers);
            if (triggered) { await f.Say("Ready"); }
            else { f.Clock.Advance(200); await f.Flush(); }
            Assert.AreEqual(triggered, EDDI.Instance.State.ContainsKey("report"));
            Assert.AreEqual(0, f.Clock.ActiveTimers);
        }

        [TestMethod]
        public void FunctionValidatesTheNewSignatureAndRejectsTheOldOrder()
        {
            var scripts = new Dictionary<string, Script>
            {
                ["Report"] = new("Report", null, false, "Report"), ["Ready"] = new("Ready", null, true, ""),
                ["Fallback"] = new("Fallback", null, false, "Fallback"), ["Test"] = new("Test", null, false, "")
            };
            var resolver = new ScriptResolver(scripts);
            foreach (var expression in new[] {
                "SpeakAfter('Report', 'Ready', 200)", "SpeakAfter('Report', 'Ready', 200, ['mode': 'old'])",
                "SpeakAfter('Ready', 200)", "SpeakAfter('Missing', 200, 'Report', void)",
                "SpeakAfter('', 200, 'Report', void)", "SpeakAfter(3, 200, 'Report', void)",
                "SpeakAfter('Ready', 200, 'Missing', void)", "SpeakAfter('Ready', 200, ' ', void)",
                "SpeakAfter('Ready', 200, 3, void)", "SpeakAfter('Ready', 200, 'Report', 'Missing')",
                "SpeakAfter('Ready', 200, 'Report', 3)", "SpeakAfter('Ready', 200, 'Report', [])",
                "SpeakAfter('Ready', 0, 'Report', void)", "SpeakAfter('Ready', -1, 'Report', void)",
                "SpeakAfter('Ready', 30001, 'Report', void)", "SpeakAfter('Ready', 0.5, 'Report', void)",
                "SpeakAfter('Ready', '200', 'Report', void)", "SpeakAfter('Ready', 200, 'Report', void, 3)" })
            {
                scripts["Test"].Value = "{" + expression + "}"; var called = false;
                resolver.resolveFromName("Test", new(), true, _ => called = true);
                Assert.IsFalse(called, expression);
            }
            scripts["Test"].Value = "{SpeakAfter(' rEaDy ', 200, ' rEpOrT ', ' fAlLbAcK ', ['mode': 'test'])}";
            DeferredSpeechRequest request = null;
            resolver.resolveFromName("Test", new(), true, r => request = r);
            Assert.IsNotNull(request);
            Assert.AreEqual("Ready", request.TriggerScript); Assert.AreEqual(200, request.TimeoutMs);
            Assert.AreEqual("Report", request.ScriptIfTriggered); Assert.AreEqual("Fallback", request.ScriptIfTimedOut);
            Assert.AreEqual("test", request.Args.Fields.First().Value.AsString);
            Assert.Contains("only available", resolver.resolveFromName("Test", new(), true));
        }
    }
}
