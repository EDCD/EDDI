using Cottle;
using JetBrains.Annotations;
using System;
using System.Collections.Generic;
using System.Linq;

namespace EddiScriptResolverService.CustomFunctions
{
    [UsedImplicitly]
    [method: UsedImplicitly]
#pragma warning disable CS9113 // Parameter `context` is included in the signature but isn't required
    public class SpeakAfter ( IContext context, IReadOnlyDictionary<string, IScriptDefinition> scripts ) : ICustomFunction
#pragma warning restore CS9113 // Parameter `context` is included in the signature but isn't required
    {
        public string name => "SpeakAfter";
        public FunctionCategory Category => FunctionCategory.Voice;
        public string description => Properties.CustomFunctions_Untranslated.SpeakAfter;
        public Type ReturnType => typeof( string );

        // Supplied for this render only by the Speech Responder. No global callback or background Cottle runtime.
        public Action<DeferredSpeechRequest> Schedule { get; set; }

        public IFunction function => Function.CreateNativeMinMax( ( runtime, values, writer ) =>
        {
            var triggerScript =  ResolveScriptName( values[ 0 ] )  ?? throw new ArgumentException( "SpeakAfter requires the name of an existing trigger script." );

            if ( values[ 1 ].Type != ValueContent.Number || values[ 1 ].AsNumber < 1 ||
                 values[ 1 ].AsNumber > 30000 || values[ 1 ].AsNumber != Math.Truncate( values[ 1 ].AsNumber ) )
            {
                throw new ArgumentException( "SpeakAfter requires a whole-number timeout from 1 to 30000 milliseconds." );
            }

            var scriptIfTriggered =  ResolveScriptName( values[ 2 ] )  ?? throw new ArgumentException( "SpeakAfter requires the name of an existing script to run when triggered." );

            string scriptIfTimedOut = null;
            if ( values.Count > 3 && values[ 3 ].Type != ValueContent.Void &&
                 !( values[ 3 ].Type == ValueContent.String && string.IsNullOrWhiteSpace( values[ 3 ].AsString ) ) )
            {
                scriptIfTimedOut = ResolveScriptName( values[ 3 ] ) ?? throw new ArgumentException( "SpeakAfter requires an existing timeout script, void, or an empty string." );
            }

            var args = values.Count > 4 ? values[ 4 ] : Value.EmptyMap;
            if ( args.Type is not ValueContent.Void and not ValueContent.Map )
            {
                throw new ArgumentException( "SpeakAfter arguments must be a map." );
            }

            if ( Schedule is null )
            {
                throw new InvalidOperationException( "SpeakAfter is only available during Speech Responder script evaluation." );
            }

            Schedule( new DeferredSpeechRequest( triggerScript, (int)values[ 1 ].AsNumber,
                scriptIfTriggered, scriptIfTimedOut, args ) );
            return string.Empty;
        }, 3, 5 );

        private string ResolveScriptName ( Value value )
        {
            if ( value.Type != ValueContent.String ) { return null; }
            var name = value.AsString.Trim();
            if ( name.Length == 0 ) { return null; }

            // Keep the existing key for rendering and completion matching. Prefer
            // an exact match when a personality has names differing only by case.
            return scripts.Keys.FirstOrDefault( key => key == name ) ??
                   scripts.Keys.FirstOrDefault( key => string.Equals( key, name, StringComparison.OrdinalIgnoreCase ) );
        }
    }
}
