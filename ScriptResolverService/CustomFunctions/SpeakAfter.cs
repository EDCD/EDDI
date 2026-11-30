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
            var scriptName = ResolveScriptName( values[ 0 ] );

            if ( scriptName is null )
            {
                throw new ArgumentException( "SpeakAfter requires the name of an existing script." );
            }
            
            var waitFor = ResolveScriptName( values[ 1 ] );
            if ( waitFor is null )
            {
                throw new ArgumentException( "SpeakAfter requires the name of an existing script to wait for." );
            }

            if ( values[ 2 ].Type != ValueContent.Number || values[ 2 ].AsNumber < 1 ||
                 values[ 2 ].AsNumber > 30000 || values[ 2 ].AsNumber != Math.Truncate( values[ 2 ].AsNumber ) )
            {
                throw new ArgumentException( "SpeakAfter requires a whole-number maximum wait from 1 to 30000 milliseconds." );
            }

            var args = values.Count > 3 ? values[ 3 ] : Value.EmptyMap;
            if ( args.Type is not ValueContent.Void and not ValueContent.Map )
            {
                throw new ArgumentException( "SpeakAfter arguments must be a map." );
            }

            if ( Schedule is null )
            {
                throw new InvalidOperationException( "SpeakAfter is only available during Speech Responder script evaluation." );
            }

            Schedule( new DeferredSpeechRequest( scriptName, waitFor, (int)values[ 2 ].AsNumber, args ) );
            return string.Empty;
        }, 3, 4 );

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
