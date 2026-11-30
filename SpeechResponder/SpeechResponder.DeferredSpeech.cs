using EddiScriptResolverService;
using EddiSpeechService;
using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace EddiSpeechResponder
{
    public partial class SpeechResponder
    {
        private readonly object deferredLock = new();
        private readonly List<PendingSpeech> pendingSpeech = new();
        private readonly SpeechService speechService;
        private readonly TimeProvider timeProvider;
        private long deferredGeneration;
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
            internal bool Ready;
            internal volatile bool Cancelled;
        }

        private long DeferredGeneration { get { lock (deferredLock) { return deferredGeneration; } } }

        private void ClearDeferredSpeech ()
        {
            lock (deferredLock)
            {
                deferredGeneration++;
                CancelDeferredSpeech(null);
            }
        }

        // Subscribed only while requests are pending or being evaluated. Clearing
        // queued speech also cancels work that has not reached the queue yet.
        private void CancelDeferredSpeech () => CancelDeferredSpeech(renderingSpeech);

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

        private void StopListeningIfIdle ()
        {
            if (pendingSpeech.Count == 0 && listeningForSpeechClear)
            {
                Speech.SpeechManager.SpeechClearing -= CancelDeferredSpeech;
                listeningForSpeechClear = false;
            }
        }

        private void RemovePendingSpeech (PendingSpeech entry)
        {
            // Caller holds deferredLock. Ready deferred scripts retain their subscription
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
                    Deadline = timeProvider.GetUtcNow().AddMilliseconds(request.MaximumWaitMs), Render = render
                };
                pendingSpeech.Add(entry);
                if (!listeningForSpeechClear)
                {
                    Speech.SpeechManager.SpeechClearing += CancelDeferredSpeech;
                    listeningForSpeechClear = true;
                }
                try
                {
                    entry.Timer = timeProvider.CreateTimer(_ =>
                    {
                        lock (deferredLock)
                        {
                            if (!entry.Ready)
                            {
                                entry.Cancelled = true;
                                RemovePendingSpeech(entry);
                            }
                        }
                    }, null, TimeSpan.FromMilliseconds(request.MaximumWaitMs), Timeout.InfiniteTimeSpan);
                    if (entry.Cancelled) { entry.Timer.Dispose(); }
                }
                catch
                {
                    entry.Cancelled = true;
                    RemovePendingSpeech(entry);
                    throw;
                }
            }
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
                    if (entry.Ready) { continue; }
                    if (entry.Deadline <= now)
                    {
                        entry.Cancelled = true;
                        RemovePendingSpeech(entry);
                    }
                    else if (entry.Request.WaitForScript == scriptName && !ReferenceEquals(entry.Invocation, invocation))
                    {
                        entry.Ready = true;
                        entry.Timer.Dispose();
                        ready.Add(entry);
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
