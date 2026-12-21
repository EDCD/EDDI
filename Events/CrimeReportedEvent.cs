using EddiDataDefinitions;
using System;
using System.Collections.Generic;
using Utilities;

namespace EddiEvents
{
    [PublicAPI]
    public class CrimeReportedEvent(DateTime timestamp, string crimetype, string victim, List<CrimeReportedJurisdiction> jurisdictions)
        : Event(timestamp, NAME)
    {
        public const string NAME = "Crime reported";
        public const string DESCRIPTION = "Triggered when your criminal activity is reported";
        public static readonly string[] SAMPLES = 
        { 
            "{\"timestamp\":\"2026-12-09T06:41:23Z\",\"event\":\"CommitCrime\",\"CrimeType\":\"dockingMinorBlockingLandingPad\",\"Jurisdictions\":[{\"Type\":\"Faction\",\"Name\":\"Crom Silver Boys\",\"FactionID\":633675453138,\"Fine\":800,\"Confirmed\":true,\"Hostile\":false},{\"Type\":\"Power\",\"Name\":\"Zemina Torval\",\"PowerID\":200120,\"Fine\":200,\"Confirmed\":true,\"Hostile\":false}]}",
            "{ \"timestamp\":\"2026-12-10T06:35:14Z\", \"event\":\"CommitCrime\", \"CrimeType\":\"onFoot_assault\", \"Victim\":\"Samuel Mayer\", \"Jurisdictions\":[ { \"Type\":\"Faction\", \"Name\":\"The Fuel Rats Mischief\", \"FactionID\":180149016816751322, \"Bounty\":2400, \"Confirmed\":false, \"Hostile\":true }, { \"Type\":\"Power\", \"Name\":\"Aisling Duval\", \"PowerID\":200020, \"Bounty\":600, \"Confirmed\":false, \"Hostile\":false } ] }"
        };

        [PublicAPI("The type of crime committed")]
        public string crimetype { get; } = crimetype;

        [PublicAPI("The localized description of the crime")]
        public string crime => Crime.FromEDName(crimetype)?.localizedName;

        [PublicAPI("The victim, when reported")]
        public string victim { get; } = victim;

        [PublicAPI("The jurisdiction-specific crime data")]
        public List<CrimeReportedJurisdiction> jurisdictions { get; } = jurisdictions;

        public static bool Handle ( DateTime timestamp, string line, IDictionary<string, object> data, ref List<Event> events, bool fromLogLoad )
        {
            var crimetype = JsonParsing.getString(data, "CrimeType");
            var victim = JsonParsing.getString(data, "Victim");

            if ( !string.IsNullOrEmpty( JsonParsing.getString( data, "Victim_Localised" ) ) )
            {
                // This is an NPC with a symbolic name
                victim = NpcAuthorityShip.EDNameExists( victim )
                    ? NpcAuthorityShip.FromEDName( victim )?.localizedName
                    : JsonParsing.getString( data, "Victim_Localised" );
            }

            events.Add( new CrimeReportedEvent( timestamp, crimetype, victim, EventParsing.ReportedCrimeJurisdictions( data ) ) { raw = line, fromLoad = fromLogLoad } );

            return true;
        }
    }
}
