using EddiDataDefinitions;
using System;
using System.Collections.Generic;
using System.Linq;
using Utilities;

namespace EddiEvents
{
    [PublicAPI]
    public class CarrierJumpedEvent : Event
    {
        public const string NAME = "Carrier jumped";
        public const string DESCRIPTION = "Triggered when you are docked at a fleet carrier as it completes a jump";
        public static readonly string[] SAMPLES =
        [
            "{ \"timestamp\":\"2020-05-17T14:07:24Z\",\"event\":\"CarrierJump\",\"Docked\":true,\"StationName\":\"G53-K3Q\",\"StationType\":\"FleetCarrier\",\"MarketID\":3700571136,\"StationFaction\":{\"Name\":\"FleetCarrier\"},\"StationGovernment\":\"$government_Carrier;\",\"StationGovernment_Localised\":\"Private Ownership \",\"StationServices\":[\"dock\",\"autodock\",\"blackmarket\",\"commodities\",\"contacts\",\"exploration\",\"crewlounge\",\"rearm\",\"refuel\",\"repair\",\"engineer\",\"flightcontroller\",\"stationoperations\",\"stationMenu\",\"carriermanagement\",\"carrierfuel\",\"voucherredemption\"],\"StationEconomy\":\"$economy_Carrier;\",\"StationEconomy_Localised\":\"Private Enterprise\",\"StationEconomies\":[{\"Name\":\"$economy_Carrier;\",\"Name_Localised\":\"Private Enterprise\",\"Proportion\":1}],\"StarSystem\":\"Aparctias\",\"SystemAddress\":358797513434,\"StarPos\":[25.1875,-56.375,22.90625],\"SystemAllegiance\":\"Independent\",\"SystemEconomy\":\"$economy_Colony;\",\"SystemEconomy_Localised\":\"Colony\",\"SystemSecondEconomy\":\"$economy_Refinery;\",\"SystemSecondEconomy_Localised\":\"Refinery\",\"SystemGovernment\":\"$government_Dictatorship;\",\"SystemGovernment_Localised\":\"Dictatorship\",\"SystemSecurity\":\"$SYSTEM_SECURITY_medium;\",\"SystemSecurity_Localised\":\"Medium Security\",\"Population\":80000,\"Body\":\"Aparctias\",\"BodyID\":0,\"BodyType\":\"Star\",\"Powers\":[\"Yuri Grom\"],\"PowerplayState\":\"Exploited\",\"Factions\":[{\"Name\":\"Union of Aparctias Future\",\"FactionState\":\"None\",\"Government\":\"Democracy\",\"Influence\":0.062,\"Allegiance\":\"Federation\",\"Happiness\":\"$Faction_HappinessBand2;\",\"Happiness_Localised\":\"Happy\",\"MyReputation\":0},{\"Name\":\"Monarchy of Aparctias\",\"FactionState\":\"None\",\"Government\":\"Feudal\",\"Influence\":0.035,\"Allegiance\":\"Independent\",\"Happiness\":\"$Faction_HappinessBand2;\",\"Happiness_Localised\":\"Happy\",\"MyReputation\":0},{\"Name\":\"Aparctias Purple Council\",\"FactionState\":\"Boom\",\"Government\":\"Anarchy\",\"Influence\":0.049,\"Allegiance\":\"Independent\",\"Happiness\":\"$Faction_HappinessBand2;\",\"Happiness_Localised\":\"Happy\",\"MyReputation\":0,\"ActiveStates\":[{\"State\":\"Boom\"}]},{\"Name\":\"Beta-3 Tucani Silver Allied Net\",\"FactionState\":\"None\",\"Government\":\"Corporate\",\"Influence\":0.096,\"Allegiance\":\"Federation\",\"Happiness\":\"$Faction_HappinessBand2;\",\"Happiness_Localised\":\"Happy\",\"MyReputation\":0.32538},{\"Name\":\"Falcons' Nest\",\"FactionState\":\"None\",\"Government\":\"Confederacy\",\"Influence\":0.078,\"Allegiance\":\"Federation\",\"Happiness\":\"$Faction_HappinessBand2;\",\"Happiness_Localised\":\"Happy\",\"MyReputation\":0,\"RecoveringStates\":[{\"State\":\"NaturalDisaster\",\"Trend\":0}]},{\"Name\":\"EG Union\",\"FactionState\":\"War\",\"Government\":\"Dictatorship\",\"Influence\":0.34,\"Allegiance\":\"Independent\",\"Happiness\":\"$Faction_HappinessBand2;\",\"Happiness_Localised\":\"Happy\",\"MyReputation\":0,\"ActiveStates\":[{\"State\":\"Boom\"},{\"State\":\"War\"}]},{\"Name\":\"Paladin Consortium\",\"FactionState\":\"War\",\"Government\":\"Democracy\",\"Influence\":0.34,\"Allegiance\":\"Independent\",\"Happiness\":\"$Faction_HappinessBand2;\",\"Happiness_Localised\":\"Happy\",\"MyReputation\":0,\"PendingStates\":[{\"State\":\"Boom\",\"Trend\":0},{\"State\":\"CivilLiberty\",\"Trend\":0}],\"ActiveStates\":[{\"State\":\"War\"}]}],\"SystemFaction\":{\"Name\":\"EG Union\",\"FactionState\":\"War\"},\"Conflicts\":[{\"WarType\":\"war\",\"Status\":\"active\",\"Faction1\":{\"Name\":\"EG Union\",\"Stake\":\"Hancock Refinery\",\"WonDays\":1},\"Faction2\":{\"Name\":\"Paladin Consortium\",\"Stake\":\"\",\"WonDays\":0}}]}",
            "{ \"timestamp\":\"2024-10-19T19:54:13Z\", \"event\":\"CarrierJump\", \"Docked\":true, \"StationName\":\"G53-K3Q\", \"StationType\":\"FleetCarrier\", \"MarketID\":3700571136, \"StationFaction\":{ \"Name\":\"FleetCarrier\" }, \"StationGovernment\":\"$government_Carrier;\", \"StationGovernment_Localised\":\"Private Ownership\", \"StationServices\":[ \"dock\", \"autodock\", \"commodities\", \"contacts\", \"crewlounge\", \"engineer\", \"flightcontroller\", \"stationoperations\", \"stationMenu\", \"carriermanagement\", \"carrierfuel\", \"socialspace\" ], \"StationEconomy\":\"$economy_Carrier;\", \"StationEconomy_Localised\":\"Private Enterprise\", \"StationEconomies\":[ { \"Name\":\"$economy_Carrier;\", \"Name_Localised\":\"Private Enterprise\", \"Proportion\":1.000000 } ], \"Taxi\":false, \"Multicrew\":false, \"StarSystem\":\"HR 6421\", \"SystemAddress\":27076330676, \"StarPos\":[-114.78125,80.71875,-4.87500], \"SystemAllegiance\":\"Federation\", \"SystemEconomy\":\"$economy_Industrial;\", \"SystemEconomy_Localised\":\"Industrial\", \"SystemSecondEconomy\":\"$economy_Refinery;\", \"SystemSecondEconomy_Localised\":\"Refinery\", \"SystemGovernment\":\"$government_Democracy;\", \"SystemGovernment_Localised\":\"Democracy\", \"SystemSecurity\":\"$SYSTEM_SECURITY_medium;\", \"SystemSecurity_Localised\":\"Medium Security\", \"Population\":12167638, \"Body\":\"HR 6421 4 a\", \"BodyID\":18, \"BodyType\":\"Planet\", \"Factions\":[ { \"Name\":\"HR 6421 Progressive Party\", \"FactionState\":\"CivilWar\", \"Government\":\"Democracy\", \"Influence\":0.219512, \"Allegiance\":\"Federation\", \"Happiness\":\"$Faction_HappinessBand2;\", \"Happiness_Localised\":\"Happy\", \"MyReputation\":94.000000, \"HomeSystem\":true, \"ActiveStates\":[ { \"State\":\"CivilWar\" } ] }, { \"Name\":\"League of HR 6421 Dominion\", \"FactionState\":\"None\", \"Government\":\"Dictatorship\", \"Influence\":0.079268, \"Allegiance\":\"Independent\", \"Happiness\":\"$Faction_HappinessBand2;\", \"Happiness_Localised\":\"Happy\", \"MyReputation\":54.556801 }, { \"Name\":\"HR 6421 United Solutions\", \"FactionState\":\"War\", \"Government\":\"Corporate\", \"Influence\":0.173780, \"Allegiance\":\"Independent\", \"Happiness\":\"$Faction_HappinessBand2;\", \"Happiness_Localised\":\"Happy\", \"MyReputation\":35.049999, \"ActiveStates\":[ { \"State\":\"War\" } ] }, { \"Name\":\"Traditional HR 6421 Law Party\", \"FactionState\":\"None\", \"Government\":\"Dictatorship\", \"Influence\":0.108740, \"Allegiance\":\"Independent\", \"Happiness\":\"$Faction_HappinessBand2;\", \"Happiness_Localised\":\"Happy\", \"MyReputation\":74.720001 }, { \"Name\":\"Co-operative of HIP 82896\", \"FactionState\":\"War\", \"Government\":\"Cooperative\", \"Influence\":0.173780, \"Allegiance\":\"Independent\", \"Happiness\":\"$Faction_HappinessBand2;\", \"Happiness_Localised\":\"Happy\", \"MyReputation\":27.235001, \"ActiveStates\":[ { \"State\":\"War\" } ] }, { \"Name\":\"HR 6421 Purple Partnership\", \"FactionState\":\"None\", \"Government\":\"Anarchy\", \"Influence\":0.025407, \"Allegiance\":\"Independent\", \"Happiness\":\"$Faction_HappinessBand2;\", \"Happiness_Localised\":\"Happy\", \"MyReputation\":7.420000 }, { \"Name\":\"Children of Raxxla\", \"FactionState\":\"CivilWar\", \"Government\":\"Anarchy\", \"Influence\":0.219512, \"Allegiance\":\"Independent\", \"Happiness\":\"$Faction_HappinessBand2;\", \"Happiness_Localised\":\"Happy\", \"MyReputation\":100.000000, \"ActiveStates\":[ { \"State\":\"CivilWar\" } ] } ], \"SystemFaction\":{ \"Name\":\"HR 6421 Progressive Party\", \"FactionState\":\"CivilWar\" }, \"Conflicts\":[ { \"WarType\":\"civilwar\", \"Status\":\"active\", \"Faction1\":{ \"Name\":\"HR 6421 Progressive Party\", \"Stake\":\"Serebrov Terminal\", \"WonDays\":0 }, \"Faction2\":{ \"Name\":\"Children of Raxxla\", \"Stake\":\"Julian Legacy\", \"WonDays\":1 } }, { \"WarType\":\"war\", \"Status\":\"active\", \"Faction1\":{ \"Name\":\"HR 6421 United Solutions\", \"Stake\":\"Koh Cultivation Estate\", \"WonDays\":1 }, \"Faction2\":{ \"Name\":\"Co-operative of HIP 82896\", \"Stake\":\"\", \"WonDays\":1 } } ] }"
        ];

        // System variables

        [PublicAPI("The name of the system into which the carrier has jumped")]
        public string systemname { get; private set; }

        [PublicAPI( "The numeric system address of the system into which the carrier has jumped" )]
        public ulong systemAddress { get; private set; }

        [PublicAPI( "Metadata encoded into the unique 64 bit ID for the star system." )]
        public StarSystemId64 id64 => new( systemAddress );

        [PublicAPI("The X co-ordinate of the system into which the carrier has jumped")]
        public decimal x { get; private set; }

        [PublicAPI("The Y co-ordinate of the system into which the carrier has jumped")]
        public decimal y { get; private set; }

        [PublicAPI("The Z co-ordinate of the system into which the carrier has jumped")]
        public decimal z { get; private set; }

        [PublicAPI("The economy of the system into which the carrier has jumped, if any")]
        public string economy => systemEconomy?.localizedName;

        [PublicAPI("The secondary economy of the system into which the carrier has jumped, if any")]
        public string economy2 => systemEconomy2?.localizedName;

        [PublicAPI("The security of the system into which the carrier has jumped, if any")]
        public string security => securityLevel?.localizedName;

        [PublicAPI("The population of the system into which the carrier has jumped, if any")]
        public long? population { get; private set; }

        [PublicAPI("The faction controlling the system into which the carrier has jumped, if any")]
        public string systemfaction => controllingsystemfaction?.name;

        [PublicAPI("The state of the faction controlling the system into which the carrier has jumped, if any")]
        public string systemstate => (controllingsystemfaction?.presences.FirstOrDefault(p => p.systemAddress == systemAddress )?.FactionState ?? FactionState.None).localizedName;

        [PublicAPI("The government of the system into which the carrier has jumped, if any")]
        public string systemgovernment => (controllingsystemfaction?.Government ?? Government.None).localizedName;

        [PublicAPI("The allegiance of the system into which the carrier has jumped, if any")]
        public string systemallegiance => (controllingsystemfaction?.Allegiance ?? Superpower.None).localizedName;

        [PublicAPI("A list of faction objects describing the factions in the system, if any")]
        public List<Faction> factions { get; private set; }

        [PublicAPI("A list of conflict objects describing any conflicts between factions in the system, if any")]
        public List<Conflict> conflicts { get; private set; }

        // Powerplay properties

        [PublicAPI( "The localized powerplay power controlling the star system, if any.  If the star system is `Unoccupied` or `Contested` then this will be empty." )]
        public string power => ( Power ?? Power.None ).localizedName;

        [PublicAPI( "The localized names of powerplay powers having star systems with acquisition radii which overlap the star system, less the controlling power, if any" )]
        public List<string> nearbypowers => NearbyPowers?
            .Select( p => p.localizedName )
            .ToList();

        [PublicAPI( "The localized names of powerplay powers with at least 30% progress towards acquiring control of an uncontrolled star system, if any, in descending order" )]
        public List<string> contestingpowers => ContestingPowers?
            .Select( p => p.localizedName )
            .ToList();

        [PublicAPI( "The localized state of powerplay efforts within the star system" )]
        public string powerstate => ( PowerState ?? PowerplayState.Unoccupied ).localizedName;

        [PublicAPI( "The powerplay power controlling the star system, if any, as an object." )]
        public Power Power { get; private set; }

        [PublicAPI( "Powerplay powers having star systems with acquisition radii which overlap the star system, less the controlling power, if any, as objects" )]
        public List<Power> NearbyPowers { get; set; }

        [PublicAPI( "Powerplay powers with at least 30% progress towards acquiring control of an uncontrolled star system, if any, as objects, in descending order" )]
        public List<Power> ContestingPowers => powerAcquisitionProgress?
            .Where( kvp => kvp.progress >= 30 )
            .Select( kvp => kvp.Power )
            .ToList() ?? [ ];

        [PublicAPI( "The state of powerplay efforts within the star system, as an object" )]
        public PowerplayState PowerState { get; private set; }

        [PublicAPI( "The progress of nearby powerplay powers towards obtaining control of the star system, as a list of objects with keys Power (as an object) and progress (as a percent)" )]
        public List<PowerAcquisitionProgress> powerAcquisitionProgress { get; private set; }

        [PublicAPI( "The percent progress of the controlling power, if any, in consolidating control over the star system. Values below 0% indicate a reduction in the control level at the end of the cycle while values above 100% indicate an increase in the control level at the end of the cycle (if the current control state is less than 'Stronghold')" )]
        public decimal powerControlProgress { get; set; }

        [PublicAPI( "The control points accumulated by the controlling power via powerplay reinforcement activities during the current cycle" )]
        public int powerReinforcementControlPoints { get; set; }

        [PublicAPI( "The control points lost by the controlling power via powerplay undermining activities during the current cycle" )]
        public int powerUnderminingControlPoints { get; set; }

        // Body variables

        [PublicAPI("The nearest body to the carrier, if any")]
        public string bodyname { get; private set; }

        [PublicAPI( "The numeric ID of the body nearest body to the carrier, if any" )]
        public long? bodyId { get; private set; }

        [PublicAPI("The type of the body nearest to the carrier, if any")]
        public string bodytype => bodyType?.localizedName;

        [PublicAPI("The short name of the nearest body, if any")]
        public string shortname => Body.GetShortName(bodyname, systemname);

        // Carrier variables

        [PublicAPI("The name of the carrier")]
        public string carriername { get; private set; }

        [PublicAPI( "The carrier's numeric ID" )]
        public long? carrierID { get; set; }

        [PublicAPI( "The carrier type (e.g. Fleet Carrier or Squadron Carrier), as an object with 'localizedName' and 'invariantName' properties" )]
        public StationModel carrierType { get; private set; }

        // Thargoid War
        [PublicAPI( "Thargoid war data, when applicable" )]
        public ThargoidWar ThargoidWar { get; private set; }

        // These properties are not intended to be user facing
        public bool docked { get; private set; }

        public bool onFoot { get; private set; }

        public Economy systemEconomy { get; private set; }

        public Economy systemEconomy2 { get; private set; }

        public Faction controllingsystemfaction { get; private set; }

        public SecurityLevel securityLevel { get; private set; }

        public BodyType bodyType { get; private set; }

        public Faction carrierFaction { get; private set; }

        public List<StationService> carrierServices { get; private set; }

        public List<EconomyShare> carrierEconomies { get; private set; }

        public static bool Handle ( DateTime timestamp, string line, IDictionary<string, object> data, ref List<Event> events, bool fromLogLoad )
        {
            // Get destination star system data
            var systemName = JsonParsing.getString( data, "StarSystem" );
            data.TryGetValue( "StarPos", out var starposVal );
            var starPos = (List<object>)starposVal;
            var x = Math.Round( JsonParsing.getDecimal( "X", starPos?[ 0 ] ) * 32 ) /
                                            (decimal)32.0;
            var y = Math.Round( JsonParsing.getDecimal( "Y", starPos?[ 1 ] ) * 32 ) /
                                            (decimal)32.0;
            var z = Math.Round( JsonParsing.getDecimal( "Z", starPos?[ 2 ] ) * 32 ) /
                                            (decimal)32.0;
            var systemAddress = JsonParsing.getULong( data, "SystemAddress" );
            var systemEconomy =
                                        Economy.FromEDName( JsonParsing.getString( data, "SystemEconomy" ) );
            var systemEconomy2 =
                                        Economy.FromEDName( JsonParsing.getString( data, "SystemSecondEconomy" ) );
            var systemSecurity =
                                        SecurityLevel.FromEDName( JsonParsing.getString( data, "SystemSecurity" ) );
            systemSecurity.fallbackLocalizedName =
                JsonParsing.getString( data, "SystemSecurity_Localised" );
            var systemPopulation = JsonParsing.getOptionalLong( data, "Population" );

            // Get destination body data (if any)
            var bodyName = JsonParsing.getString( data, "Body" );
            var bodyId = JsonParsing.getOptionalLong( data, "BodyID" );
            var bodyType = BodyType.FromEDName( JsonParsing.getString( data, "BodyType" ) ) ??
                                                   BodyType.None;
            // Get carrier data (may not be present when on-foot at a fleet carrier but not docked)
            var carrierId = JsonParsing.getOptionalLong( data, "MarketID" );
            EventParsing.StationNameAndType( data, out var carrierName, out _, out var carrierType );

            // Get carrier services data (may not be present when on-foot at a fleet carrier but not docked)
            var stationServices = new List<StationService>();
            data.TryGetValue( "StationServices", out var stationserviceVal );
            var stationservices =
                                        ( stationserviceVal as List<object> )?.Cast<string>()?.ToList() ??
                                        [ ];
            foreach ( var service in stationservices )
            {
                stationServices.Add( StationService.FromEDName( service ) );
            }

            // Get carrier economies and their shares (may not be present when on-foot at a fleet carrier but not docked)
            data.TryGetValue( "StationEconomies", out var economiesVal );
            var economies = economiesVal as List<object> ?? [ ];
            var stationEconomies = new List<EconomyShare>();
            foreach ( var economyShareVal in economies )
            {
                if ( economyShareVal is Dictionary<string, object> economyshare )
                {
                    var economy =
                                                Economy.FromEDName( JsonParsing.getString( economyshare, "Name" ) );
                    economy.fallbackLocalizedName =
                        JsonParsing.getString( economyshare, "Name_Localised" );
                    var share = JsonParsing.getDecimal( economyshare, "Proportion" );
                    if ( economy != Economy.None && share > 0 )
                    {
                        stationEconomies.Add( new EconomyShare( economy, share ) );
                    }
                }
            }

            // Parse factions array data
            var factions = new List<Faction>();
            data.TryGetValue( "Factions", out var factionsVal );
            if ( factionsVal != null )
            {
                factions = EventParsing.Factions( factionsVal, systemName, systemAddress );
            }
            var systemfaction = EventParsing.Faction( data, "System", systemName, systemAddress, factions );
            var stationFaction = EventParsing.Faction( data, "Station", systemName, systemAddress, factions );

            // Parse conflicts array data
            var conflicts = new List<Conflict>();
            data.TryGetValue( "Conflicts", out var conflictsVal );
            if ( conflictsVal != null )
            {
                conflicts = EventParsing.FactionConflicts( conflictsVal, factions );
            }

            // Powerplay data (if pledged)
            EventParsing.PowerplayDetails( data, systemAddress, out var controllingPower,
                out var powersInAcquisitionRange, out var powerplayState,
                out var powerAcquisitionProgress,
                out var powerplayControlProgress, out var powerplayReinforcementControlPoints,
                out var powerplayUnderminingControlPoints );

            // Thargoid war data (if any)
            EventParsing.ThargoidWarData( data, out var thargoidWar );

            var docked = JsonParsing.getBool( data, "Docked" );
            var onFoot = JsonParsing.getOptionalBool( data, "OnFoot" ) ?? false;

            events.Add( new CarrierJumpedEvent( timestamp, systemName, systemAddress, x, y, z,
                bodyName, bodyId, bodyType, docked, onFoot, carrierName, carrierType, carrierId,
                stationServices, systemfaction, stationFaction, factions, conflicts,
                stationEconomies, systemEconomy, systemEconomy2, systemSecurity,
                systemPopulation, controllingPower, powersInAcquisitionRange, powerplayState,
                powerAcquisitionProgress, powerplayControlProgress,
                powerplayReinforcementControlPoints, powerplayUnderminingControlPoints,
                thargoidWar )
            { raw = line, fromLoad = fromLogLoad } );
            return true;
        }

        public void ResolveBodyType ( BodyType resolvedBodyType )
        {
            bodyType = resolvedBodyType ?? bodyType;
        }

        public CarrierJumpedEvent ( DateTime timestamp, string systemName, ulong systemAddress, decimal x, decimal y,
            decimal z, string bodyName, long? bodyId, BodyType bodyType, bool docked, bool onFoot, string carrierName,
            StationModel carrierType, long? carrierId, List<StationService> stationServices, Faction systemFaction,
            Faction stationFaction, List<Faction> factions, List<Conflict> conflicts,
            List<EconomyShare> stationEconomies, Economy systemEconomy, Economy systemEconomy2,
            SecurityLevel systemSecurity, long? systemPopulation, Power controllingPower, List<Power> powerplayPowers,
            PowerplayState powerplayState, List<PowerAcquisitionProgress> powerAcquisitionProgress,
            decimal powerplayControlProgress, int powerplayReinforcementControlPoints,
            int powerplayUnderminingControlPoints, ThargoidWar thargoidWar ) : base( timestamp, NAME )
        {
            // System
            this.systemname = systemName;
            this.systemAddress = systemAddress;
            this.x = x;
            this.y = y;
            this.z = z;
            this.controllingsystemfaction = systemFaction;
            this.systemEconomy = ( systemEconomy ?? Economy.None );
            this.systemEconomy2 = ( systemEconomy2 ?? Economy.None );
            this.securityLevel = systemSecurity ?? SecurityLevel.UnPoliced;
            this.population = systemPopulation;
            this.factions = factions ?? [ ];
            this.conflicts = conflicts ?? [ ];
            this.ThargoidWar = thargoidWar;

            // Body
            this.bodyname = bodyName;
            this.bodyId = bodyId;
            this.bodyType = bodyType ?? BodyType.None;

            // Carrier
            this.docked = docked;
            this.onFoot = onFoot;
            this.carrierID = carrierId;
            this.carriername = carrierName;
            this.carrierType = carrierType;
            this.carrierFaction = stationFaction;
            this.carrierServices = stationServices ?? [ ];
            this.carrierEconomies = stationEconomies ?? [ ];

            // Powerplay
            this.Power = controllingPower;
            this.NearbyPowers = powerplayPowers?
                .Where( p => p.edname != Power?.edname )
                .ToList();
            this.PowerState = powerplayState ?? PowerplayState.Unoccupied;
            this.powerAcquisitionProgress = powerAcquisitionProgress;
            this.powerControlProgress = powerplayControlProgress;
            this.powerReinforcementControlPoints = powerplayReinforcementControlPoints;
            this.powerUnderminingControlPoints = powerplayUnderminingControlPoints;
        }
    }
}