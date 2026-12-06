using Cottle;

namespace EddiScriptResolverService
{
    public sealed record DeferredSpeechRequest (
        string TriggerScript, int TimeoutMs, string ScriptIfTriggered, string ScriptIfTimedOut, Value Args );
}
