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
            "{ \"timestamp\":\"2026-12-13T01:38:07Z\", \"event\":\"CrimeBountyPayoff\", \"WasGlobalPayoff\":1, \"MaxTierPaidOff\":2, \"Jurisdictions\":[ { \"Type\":\"Power\", \"Name\":\"Aisling Duval\", \"PowerID\":200020, \"CrimeTier\":2, \"Bounty\":133400, \"Fine\":0 } ] }",
            "{ \"timestamp\":\"2026-12-10T06:54:52Z\", \"event\":\"CrimeBountyPayoff\", \"WasGlobalPayoff\":1, \"MaxTierPaidOff\":2, \"Jurisdictions\":[ { \"Type\":\"Faction\", \"Name\":\"The Fuel Rats Mischief\", \"FactionID\":180149016816751322, \"CrimeTier\":2, \"Bounty\":316800, \"Fine\":3200 }, { \"Type\":\"Power\", \"Name\":\"Aisling Duval\", \"PowerID\":200020, \"CrimeTier\":2, \"Bounty\":79200, \"Fine\":800 } ] }",
            "{ \"timestamp\":\"2026-12-14T02:27:39Z\", \"event\":\"CrimeBountyPayoff\", \"WasGlobalPayoff\":1, \"MaxTierPaidOff\":3, \"Jurisdictions\":[ { \"Type\":\"Faction\", \"Name\":\"The Sovereign Justice Collective\", \"FactionID\":144115859566962105, \"CrimeTier\":1, \"Bounty\":0, \"Fine\":800 }, { \"Type\":\"PilotsFederation\", \"Name\":\"$faction_PilotsFederation;\", \"Name_Localised\":\"Pilots' Federation\", \"CrimeTier\":0, \"Bounty\":0, \"Fine\":0 }, { \"Type\":\"Faction\", \"Name\":\"The Fuel Rats Mischief\", \"FactionID\":180149016816751322, \"CrimeTier\":3, \"Bounty\":548000, \"Fine\":0 } ] }",
            "{ \"timestamp\":\"2026-12-14T00:00:00Z\", \"event\":\"CrimeBountyPayoff\", \"WasGlobalPayoff\":0, \"Jurisdictions\":[ { \"Type\":\"Faction\", \"Name\":\"The Sovereign Justice Collective\", \"FactionID\":144115859566962105, \"CrimeTier\":1, \"Bounty\":0, \"Fine\":526 } ] }"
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
