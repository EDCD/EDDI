using EddiScriptResolverService;
using EddiSpeechService;
using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Utilities;

namespace EddiSpeechResponder
{
    public partial class SpeechResponder
    {
        private readonly object deferredLock = new();
        private readonly SemaphoreSlim scriptExecution = new(1, 1);
        private readonly List<PendingSpeech> pendingSpeech = new();
        private readonly SpeechService speechService;
        private readonly TimeProvider timeProvider;
        private long deferredGeneration;
        private long speechClearGeneration;
        private int ordinaryInvocations;
        private bool listeningForSpeechClear;

        // Cottle renders synchronously. A StopSpeaking() issued by the current
        // script clears other work, while external callers still cancel its output.
        [ThreadStatic] private static PendingSpeech renderingSpeech;

        private SpeechService Speech => speechService ?? SpeechService.Instance;

        private sealed class PendingSpeech
        {
            internal DeferredSpeechRequest Request;
            internal object Invocation;
            internal DateTimeOffset Deadline;
            internal Func<PendingSpeech, Task> Render;
            internal ITimer Timer;
            internal string SelectedScriptName;
            internal volatile bool Cancelled;
        }

        private long DeferredGeneration { get { lock (deferredLock) { return deferredGeneration; } } }

        private (long Generation, long ClearGeneration) BeginSpeechInvocation ()
        {
            lock (deferredLock)
            {
                ListenForSpeechClear();
                ordinaryInvocations++;
                return (deferredGeneration, speechClearGeneration);
            }
        }

        private bool CanStartSpeechInvocation (long clearGeneration)
        {
            lock (deferredLock) { return clearGeneration == speechClearGeneration; }
        }

        private void EndSpeechInvocation ()
        {
            lock (deferredLock)
            {
                ordinaryInvocations--;
                StopListeningIfIdle();
            }
        }

        private void ClearDeferredSpeech ()
        {
            lock (deferredLock)
            {
                deferredGeneration++;
                CancelDeferredSpeech(null);
            }
        }

        // Clear invalidates invocations still waiting to execute. The current
        // script may issue StopSpeaking() and still produce replacement speech.
        private void CancelDeferredSpeech ()
        {
            lock (deferredLock)
            {
                speechClearGeneration++;
                CancelDeferredSpeech(renderingSpeech);
            }
        }

        private void CancelDeferredSpeech (PendingSpeech current)
        {
            lock (deferredLock)
            {
                for (var i = pendingSpeech.Count - 1; i >= 0; i--)
                {
                    var entry = pendingSpeech[i];
                    if (ReferenceEquals(entry, current)) { continue; }
                    entry.Cancelled = true;
                    entry.Timer?.Dispose();
                    pendingSpeech.RemoveAt(i);
                }
                StopListeningIfIdle();
            }
        }

        // Also listen while ordinary invocations wait or run, even when none has
        // scheduled deferred work yet. Callers hold deferredLock.
        private void ListenForSpeechClear ()
        {
            if (!listeningForSpeechClear)
            {
                Speech.SpeechManager.SpeechClearing += CancelDeferredSpeech;
                listeningForSpeechClear = true;
            }
        }

        private void StopListeningIfIdle ()
        {
            if (ordinaryInvocations == 0 && pendingSpeech.Count == 0 && listeningForSpeechClear)
            {
                Speech.SpeechManager.SpeechClearing -= CancelDeferredSpeech;
                listeningForSpeechClear = false;
            }
        }

        private void RemovePendingSpeech (PendingSpeech entry)
        {
            // Caller holds deferredLock. Selected deferred scripts retain their subscription
            // until evaluation/enqueueing finishes, so ShutUp can still cancel them.
            pendingSpeech.Remove(entry);
            entry.Timer?.Dispose();
            StopListeningIfIdle();
        }

        private void ScheduleDeferredSpeech (DeferredSpeechRequest request, object invocation,
            long generation, PendingSpeech parent, Func<PendingSpeech, Task> render)
        {
            lock (deferredLock)
            {
                if (generation != deferredGeneration || parent?.Cancelled == true) { return; }
                var entry = new PendingSpeech
                {
                    Request = request, Invocation = invocation,
                    Deadline = timeProvider.GetUtcNow().AddMilliseconds(request.TimeoutMs), Render = render
                };
                pendingSpeech.Add(entry);
                ListenForSpeechClear();
                try
                {
                    entry.Timer = timeProvider.CreateTimer(_ =>
                    {
                        bool run;
                        lock (deferredLock)
                        {
                            run = SelectDeferredScript(entry, request.ScriptIfTimedOut);
                        }
                        if (run) { RenderTimedOutSpeechAsync(entry).SafeFireAndForget(ex => Logging.Error(ex.Message, ex)); }
                    }, null, TimeSpan.FromMilliseconds(request.TimeoutMs), Timeout.InfiniteTimeSpan);
                    if (entry.Cancelled || entry.SelectedScriptName != null) { entry.Timer.Dispose(); }
                }
                catch
                {
                    entry.Cancelled = true;
                    RemovePendingSpeech(entry);
                    throw;
                }
            }
        }

        // Caller holds deferredLock. A selected script also marks the request as
        // claimed, so completion and timeout cannot both dispatch it.
        private bool SelectDeferredScript (PendingSpeech entry, string scriptName)
        {
            if (entry.Cancelled || entry.SelectedScriptName != null) { return false; }
            entry.Timer?.Dispose();
            if (scriptName == null)
            {
                entry.Cancelled = true;
                RemovePendingSpeech(entry);
                return false;
            }
            entry.SelectedScriptName = scriptName;
            return true;
        }

        private async Task RenderTimedOutSpeechAsync (PendingSpeech entry)
        {
            // Reserve execution before returning from the timer, but never run
            // Cottle on its callback. Ordinary invocations use this same gate.
            await scriptExecution.WaitAsync().ConfigureAwait(false);
            try
            {
                if (!entry.Cancelled) { await Task.Run(() => entry.Render(entry)).ConfigureAwait(false); }
            }
            finally { scriptExecution.Release(); }
        }

        private List<PendingSpeech> CompletedSpeech (string scriptName, object invocation, long generation)
        {
            lock (deferredLock)
            {
                var ready = new List<PendingSpeech>();
                if (generation != deferredGeneration) { return ready; }
                var now = timeProvider.GetUtcNow();
                foreach (var entry in pendingSpeech.ToArray())
                {
                    if (entry.SelectedScriptName != null) { continue; }
                    if (entry.Deadline <= now)
                    {
                        if (SelectDeferredScript(entry, entry.Request.ScriptIfTimedOut)) { ready.Add(entry); }
                    }
                    else if (entry.Request.TriggerScript == scriptName && !ReferenceEquals(entry.Invocation, invocation))
                    {
                        if (SelectDeferredScript(entry, entry.Request.ScriptIfTriggered)) { ready.Add(entry); }
                    }
                }
                return ready;
            }
        }

        private Task EnqueueIfCurrent (PendingSpeech entry, Func<Task> enqueue)
        {
            if (entry == null) { return enqueue(); }
            lock (deferredLock)
            {
                // SayAsync enqueues synchronously. ShutUp's notification takes this
                // lock before clearing the queue, preventing canceled output returning.
                return entry.Cancelled ? Task.CompletedTask : enqueue();
            }
        }
    }
}
