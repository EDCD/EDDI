using Cottle;

namespace EddiScriptResolverService
{
    public sealed record DeferredSpeechRequest (
        string ScriptName, string WaitForScript, int MaximumWaitMs, Value Args );
}
