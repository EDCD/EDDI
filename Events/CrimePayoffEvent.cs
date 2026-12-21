using EddiDataDefinitions;
using System;
using System.Collections.Generic;
using Utilities;

namespace EddiEvents
{
    [PublicAPI]
    public class CrimePayoffEvent(DateTime timestamp, int wasglobalpayoff, List<CrimePayoffJurisdiction> jurisdictions, int? maxtierpaidoff = null)
        : Event(timestamp, NAME)
    {
        public const string NAME = "Crime payoff";
        public const string DESCRIPTION = "Triggered when the journal reports a jurisdiction-based crime payoff";
        // Synthetic example based on the community schema; not a captured transaction.
        public static readonly string[] SAMPLES = 
        {
            "{\"timestamp\":\"2026-12-09T07:00:00Z\",\"event\":\"CrimeBountyPayoff\",\"WasGlobalPayoff\":0,\"Jurisdictions\":[{\"Type\":\"Faction\",\"Name\":\"Example faction\",\"FactionID\":3932277478106,\"CrimeTier\":3,\"Bounty\":1000,\"Fine\":0}]}"
        };

        [PublicAPI("The raw integer WasGlobalPayoff value reported by the journal")]
        public int wasglobalpayoff { get; } = wasglobalpayoff;

        [PublicAPI("The MaxTierPaidOff value reported by the journal, when present; not a remaining crime tier")]
        public int? maxtierpaidoff { get; } = maxtierpaidoff;

        [PublicAPI("The jurisdiction data reported by the payoff event; amounts are not interpreted as payments or remaining balances")]
        public List<CrimePayoffJurisdiction> jurisdictions { get; } = jurisdictions;

        public static bool Handle ( DateTime timestamp, string line, IDictionary<string, object> data, ref List<Event> events, bool fromLogLoad )
        {
            events.Add( new CrimePayoffEvent( 
                    timestamp, 
                    JsonParsing.getInt( data, "WasGlobalPayoff" ), 
                    EventParsing.PayoffCrimeJurisdictions( data ), 
                    JsonParsing.getOptionalInt( data, "MaxTierPaidOff" ) 
                    ) { raw = line, fromLoad = fromLogLoad } );
            return true;
        }
    }
}
