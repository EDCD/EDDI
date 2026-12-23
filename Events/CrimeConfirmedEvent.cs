using EddiDataDefinitions;
using System;
using System.Collections.Generic;
using Utilities;

namespace EddiEvents
{
    [PublicAPI]
    public class CrimeConfirmedEvent(DateTime timestamp, List<CrimeConfirmedJurisdiction> jurisdictions)
        : Event(timestamp, NAME)
    {
        public const string NAME = "Crime confirmed";
        public const string DESCRIPTION = "Triggered when the journal reports crime confirmation for the listed jurisdictions; the list may be incomplete";
        // Captured in 4.5.0.0, build r337337/r0. The preceding offences also listed a power, absent here.
        public static readonly string[] SAMPLES =
        {
            "{\"timestamp\":\"2026-12-10T06:35:35Z\",\"event\":\"CrimeConfirm\",\"Jurisdictions\":[{\"Type\":\"Faction\",\"Name\":\"The Fuel Rats Mischief\",\"FactionID\":180149016816751322,\"ConfirmedBounty\":4800,\"ConfirmedFine\":3200}]}",
            "{ \"timestamp\":\"2026-12-20T23:10:51Z\", \"event\":\"CrimeConfirm\", \"Jurisdictions\":[ { \"Type\":\"Power\", \"Name\":\"Zemina Torval\", \"PowerID\":200120, \"ConfirmedBounty\":12400, \"ConfirmedFine\":1400 } ] }",
            "{ \"timestamp\":\"2026-12-21T03:10:06Z\", \"event\":\"CrimeConfirm\", \"Jurisdictions\":[ { \"Type\":\"Faction\", \"Name\":\"United Jeterait for Equality\", \"FactionID\":13865899009465, \"ConfirmedBounty\":0, \"ConfirmedFine\":800 } ] }"
        };

        [PublicAPI("Only the jurisdictions listed in this confirmation report; omission does not establish the state of other jurisdictions. Amounts are reported values, not additional offences or a complete balance snapshot.")]
        public List<CrimeConfirmedJurisdiction> jurisdictions { get; } = jurisdictions;

        public static bool Handle ( DateTime timestamp, string line, IDictionary<string, object> data, ref List<Event> events, bool fromLogLoad )
        {
            events.Add( new CrimeConfirmedEvent( timestamp, EventParsing.ConfirmedCrimeJurisdictions( data ) ) { raw = line, fromLoad = fromLogLoad } );
            return true;
        }
    }
}
