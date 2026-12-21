using EddiDataDefinitions;
using System;
using System.Collections.Generic;
using Utilities;

namespace EddiEvents
{
    [PublicAPI]
    public class ShipTargetedEvent (
        DateTime timestamp,
        bool targetlocked,
        Ship shipDef,
        VesselDefinition fighterDef,
        int? scanstage,
        string name,
        CombatRating rank,
        string faction,
        Power power,
        LegalStatus legalstatus,
        decimal? shieldhealth,
        decimal? hullhealth,
        string subsystem,
        decimal? subsystemhealth )
        : Event( timestamp, NAME )
    {
        public const string NAME = "Ship targeted";
        public const string DESCRIPTION = "Triggered when a non-Thargoid ship target is selected, updated, or deselected.";
        public static readonly string[] SAMPLES =
        [
            "{ \"timestamp\":\"2026-12-21T00:42:49Z\", \"event\":\"ShipTargeted\", \"TargetLocked\":true, \"Ship\":\"eagle\", \"ScanStage\":0 }",
            "{ \"timestamp\":\"2026-12-21T00:42:49Z\", \"event\":\"ShipTargeted\", \"TargetLocked\":true, \"Ship\":\"eagle\", \"ScanStage\":1, \"Faction\":\"Apinayimas Gold Camorra\" }",
            "{ \"timestamp\":\"2026-12-13T06:00:57Z\",\"event\":\"ShipTargeted\",\"TargetLocked\":true,\"Ship\":\"krait_light\",\"Ship_Localised\":\"Krait Phantom\",\"ScanStage\":2,\"ShieldHealth\":100.0,\"HullHealth\":100.0,\"Faction\":\"Partnership of Luluwala\",\"LegalStatus\":\"Hunter\",\"LocalUnconfirmedFactionFine\":0,\"LocalUnconfirmedFactionBounty\":0,\"LocalUnconfirmedPowerFine\":0,\"LocalUnconfirmedPowerBounty\":0}",
            "{ \"timestamp\":\"2026-12-13T04:42:12Z\",\"event\":\"ShipTargeted\",\"TargetLocked\":true,\"Ship\":\"anaconda\",\"ScanStage\":3,\"PilotName\":\"$npc_name_decorate:#name=leo finley;\",\"PilotName_Localised\":\"leo finley\",\"PilotRank\":\"Deadly\",\"ShieldHealth\":100.0,\"HullHealth\":100.0,\"Faction\":\"CPC 22 212 Partnership\",\"LegalStatus\":\"Hunter\",\"GlobalFine\":6000,\"GlobalBounty\":662100,\"LocalUnconfirmedFactionFine\":5400,\"LocalUnconfirmedFactionBounty\":0,\"LocalUnconfirmedPowerFine\":600,\"LocalUnconfirmedPowerBounty\":0}",
            "{ \"timestamp\":\"2026-12-21T06:03:29Z\", \"event\":\"ShipTargeted\", \"TargetLocked\":true, \"Ship\":\"eagle\", \"ScanStage\":3, \"PilotName\":\"$ShipName_Police_Independent;\", \"PilotName_Localised\":\"System Authority Vessel\", \"PilotRank\":\"Dangerous\", \"ShieldHealth\":100.000000, \"HullHealth\":100.000000, \"Faction\":\"The Sovereign Justice Collective\", \"LegalStatus\":\"Unknown\", \"GlobalFine\":0, \"GlobalBounty\":0, \"LocalUnconfirmedFactionFine\":0, \"LocalUnconfirmedFactionBounty\":0, \"LocalUnconfirmedPowerFine\":0, \"LocalUnconfirmedPowerBounty\":0, \"Subsystem\":\"$hpt_slugshot_fixed_small_name;\", \"Subsystem_Localised\":\"Frag Cannon\", \"SubsystemHealth\":100.000000 }"
        ];

        [PublicAPI( "True when a ship has been targeted. False when a target has been lost/deselected" ) ]
        public bool targetlocked { get; private set; } = targetlocked;

        [PublicAPI( "the model of the target's ship" ) ]
        public string ship => FighterDef != null ? FighterDef.localizedName : ShipDef?.model;

        [PublicAPI( "The stage of the scan (0, 1, 2, or 3). Different stages provide different information about the target.")]
        public int? scanstage { get; private set; } = scanstage;

        [PublicAPI( "The faction of the target pilot, when available (at scan state 1+)" )]
        public string faction { get; private set; } = faction;

        [PublicAPI( "The name of the target pilot, when available (at scan state 1+)" ) ]
        public string name { get; private set; } = name;

        [PublicAPI( "The aligned power of the target pilot, when available (at scan state 1+)" )]
        public string power => (Power ?? Power.None)?.localizedName;

        [PublicAPI( "The rank of the target pilot, when available (at scan state 1+)" ) ]
        public string rank => CombatRank?.localizedName;

        [PublicAPI( "The health of the target's hull, when available (at scan stage 2+)" ) ]
        public decimal? hullhealth { get; private set; } = hullhealth;

        [PublicAPI( "The legal status of the target pilot, when available (at scan stage 2+)" )]
        public string legalstatus => LegalStatus?.localizedName;

        [PublicAPI( "The health of the target's shields, when available (at scan stage 2+)" )]
        public decimal? shieldhealth { get; private set; } = shieldhealth;

        [ PublicAPI( "The subsystem targeted, when reported (at scan stage 3+ and when targeting a subsystem)" )]
        public string subsystem { get; private set; } = subsystem;

        [PublicAPI( "The health of the subsystem targeted, when available (at scan stage 3+ and when targeting a subsystem)" ) ]
        public decimal? subsystemhealth { get; private set; } = subsystemhealth;

        [PublicAPI( "The sum of the global and local unconfirmed bounty amounts reported in this update. May be incomplete when an amount is omitted, including global bounty at scan stage 2." )]
        public decimal? bounty => Target.SumReportedBounties( globalbounty, localfactionbounty, localpowerbounty );

        [PublicAPI("The target's global unpaid fines, when available (may be omitted for scan stage 2)") ]
        public decimal? globalfine { get; private set; }

        [PublicAPI( "The target's global bounty, when available (may be omitted for scan stage 2)") ]
        public decimal? globalbounty { get; private set; }

        [PublicAPI("The target's local unconfirmed faction fine, when available")]
        public decimal? localfactionfine { get; private set; }

        [PublicAPI("The target's local unconfirmed faction bounty, when available")]
        public decimal? localfactionbounty { get; private set; }

        [PublicAPI("The target's local unconfirmed power fine, when available")]
        public decimal? localpowerfine { get; private set; }

        [PublicAPI("The target's local unconfirmed power bounty, when available")]
        public decimal? localpowerbounty { get; private set; }

        // Not intended to be user facing

        public CombatRating CombatRank { get; } = rank;

        public LegalStatus LegalStatus { get; } = legalstatus;

        public Power Power { get; } = power;

        public Ship ShipDef { get; } = shipDef;

        public VesselDefinition FighterDef { get; } = fighterDef;

        public static bool Handle ( DateTime timestamp, string line, IDictionary<string, object> data, ref List<Event> events, bool fromLogLoad )
        {
            if ( fromLogLoad ) { return true; } // Skip handling this during log loading

            var targetlocked = JsonParsing.getBool(data, "TargetLocked");

            // Target locked
            var scanstage = JsonParsing.getOptionalInt(data, "ScanStage");
            VesselDefinition fighterDef = null;
            Ship shipDef = null;
            var vehicleEDName = JsonParsing.getString(data, "Ship");
            if ( vehicleEDName != null )
            {
                if ( vehicleEDName.Contains( "fighter", StringComparison.InvariantCultureIgnoreCase ) )
                {
                    fighterDef = VesselDefinition.FromEDName( vehicleEDName );
                    fighterDef.fallbackLocalizedName = JsonParsing.getString( data, "Ship_Localised" );
                }
                else
                {
                    shipDef = ShipDefinitions.FromEDModel( vehicleEDName, false );
                    if ( shipDef is null )
                    {
                        shipDef = ShipDefinitions.FromEDModel( vehicleEDName, true );
                        shipDef.model = JsonParsing.getString( data, "Ship_Localised" );
                    }
                }
            }

            // Scan stage >= 1
            var name = JsonParsing.getString(data, "PilotName");
            if ( !string.IsNullOrEmpty( JsonParsing.getString( data, "PilotName_Localised" ) ) )
            {
                // This is an NPC with a symbolic name
                name = NpcAuthorityShip.EDNameExists( name )
                    ? NpcAuthorityShip.FromEDName( name )?.localizedName
                    : JsonParsing.getString( data, "PilotName_Localised" );
            }
            var faction = JsonParsing.getString(data, "Faction");
            var power = Power.FromEDName(JsonParsing.getString(data, "Power"));

            // Sometimes we don't get a localized name when we ought to.
            // Strip out any remaining unlocalized content in the name.
            if ( !string.IsNullOrEmpty( name ) && GeneratedRegex.UnlocalizedEdNameRegex().IsMatch( name ) )
            {
                var tidiedName = GeneratedRegex.UnlocalizedEdNameRegex().Replace( name, "" ).Trim();
                if ( !string.IsNullOrEmpty( tidiedName ) )
                {
                    name = tidiedName;
                }
            }

            var rank = CombatRating.FromEDName(JsonParsing.getString(data, "PilotRank"));

            // Scan stage >= 2
            var shieldHealth = JsonParsing.getOptionalDecimal(data, "ShieldHealth");
            var hullHealth = JsonParsing.getOptionalDecimal(data, "HullHealth");
            var legalStatus = LegalStatus.FromEDName(JsonParsing.getString(data, "LegalStatus"));

            // Scan stage >= 3
            string subsystemName = null;
            decimal? subSystemHealth = null;
            if ( data.ContainsKey( "Subsystem" ) )
            {
                var subsystemEDName = JsonParsing.getString( data, "Subsystem" );
                subsystemName = subsystemEDName.StartsWith( "$ext_drive" )
                    ? EddiDataDefinitions.Properties.Modules.Thrusters // The `ShipTargeted` event uses non-standard drive names
                    : Module.FromEDName( subsystemEDName )?.localizedName;
                if ( string.IsNullOrEmpty( subsystemName ) )
                {
                    subsystemName = JsonParsing.getString( data, "Subsystem_Localised" );
                }
                subSystemHealth = JsonParsing.getOptionalDecimal( data, "SubsystemHealth" );
            }

            events.Add( new ShipTargetedEvent( timestamp, targetlocked, shipDef, fighterDef, scanstage, name, rank, faction, power, legalStatus, shieldHealth, hullHealth, subsystemName, subSystemHealth )
            {
                raw = line,
                fromLoad = fromLogLoad,

                // All scan stages
                globalfine = JsonParsing.getOptionalDecimal(data, "GlobalFine"),
                globalbounty = JsonParsing.getOptionalDecimal(data, "GlobalBounty"),
                localfactionfine = JsonParsing.getOptionalDecimal(data, "LocalUnconfirmedFactionFine"),
                localfactionbounty = JsonParsing.getOptionalDecimal(data, "LocalUnconfirmedFactionBounty"),
                localpowerfine = JsonParsing.getOptionalDecimal(data, "LocalUnconfirmedPowerFine"),
                localpowerbounty = JsonParsing.getOptionalDecimal(data, "LocalUnconfirmedPowerBounty")
            } );
            return true;
        }
    }
}
