using JetBrains.Annotations;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Runtime.Serialization;
using System.Text;
using Utilities;

namespace EddiDataDefinitions
{
    /// <summary>A ship</summary>
    public class Ship : INotifyPropertyChanged
    {
        /// <summary>the ID of this ship for this commander</summary>
        public int LocalId { get; set; }

        /// <summary>the manufacturer of the ship (Lakon, CoreDynamics etc.)</summary>
        [Utilities.PublicAPI( "the manufacturer of the ship (Lakon, Core Dynamics etc)" ), JsonIgnore]
        public string manufacturer { get; set; }

        /// <summary>the spoken manufacturer of the ship (Lakon, CoreDynamics etc.) (rendered using ssml and IPA)</summary>
        [Utilities.PublicAPI( "the manufacturer of the ship, using any phonetic pronunciation that has been set and is supported by the current voice" ), JsonIgnore]
        public string phoneticmanufacturer => SpokenManufacturer();

        /// <summary>the spoken model of the ship (Python, Anaconda, etc.) (rendered using ssml and IPA)</summary>
        [Utilities.PublicAPI( "the model of the ship, using any phonetic pronunciation that has been set and is supported by the current voice" ), JsonIgnore]
        public string phoneticmodel => SpokenModel();

        [JsonIgnore]
        public List<Translation> phoneticModel { get; set; }

        /// <summary>the size of this ship</summary>
        [JsonIgnore]
        public LandingPadSize Size { get; set; } = LandingPadSize.Small;

        /// <summary>the spoken size of this ship</summary>
        [Utilities.PublicAPI( "the size of the ship (small/medium/large)" ), JsonIgnore]
        public string size => (Size ?? LandingPadSize.Small).localizedName;

        /// <summary>specialty compartment slot sizes</summary>
        [JsonIgnore]
        public Dictionary<string, int> specialtySlotSizes 
        {
            get { return _specialtySlotSizes ??= []; }
            set { _specialtySlotSizes = value; } 
        }
        private Dictionary<string, int> _specialtySlotSizes = [];

        /// <summary>the total tonnage cargo capacity</summary>
        [Utilities.PublicAPI( "the total tonnage cargo capacity" ), JsonIgnore ]
        public int cargocapacity => compartments
            .Where( c => c.module != null )
            .Select( c => c.module )
            .Where( m => m.@class > 0 && m.edname.Contains( "CargoRack", StringComparison.InvariantCultureIgnoreCase ) )
            .Sum( m =>
            {
                // The cargo capacity is calculated using a shift operator (`<<`), equiv to 2^(@class), calculated as an integer.
                var capacity = 1 << m.@class; // 2^(@class)

                // 1E Corrosion Resistant Cargo Racks break from the rule with only one tonne of capacity, unlike 1F.
                if ( m.edname.Contains( "CorrosionProof" ) && m.@class == 1 && m.grade == "E" )
                {
                    capacity = 1;
                }

                // Special "Large" modules (e.g. available for the Panther Clipper Mk. II) have a 50% bonus to their capacity.
                capacity = m.edname.Contains( "Large", StringComparison.InvariantCultureIgnoreCase )
                    ? (int)Math.Round( capacity * 1.5 )
                    : capacity;

                // Some modules include an engineering modification which further increases their capacity. 
                foreach ( var modifier in m.modifiers )
                {
                    if ( modifier.EDName.Equals( "CargoCapacity", StringComparison.OrdinalIgnoreCase ) )
                    {
                        capacity = Convert.ToInt32( modifier.currentValue );
                        break;
                    }
                }

                return capacity;
            } );
        
        /// <summary>the value of the ship without cargo, in credits</summary>
        [Utilities.PublicAPI( "the value of the ship without cargo, in credits" )]
        public long value
        {
            get => _value;
            set
            {
                if (_value != value)
                {
                    _value = value;
                    OnPropertyChanged();
                }
            }
        }

        private long _value;

        /// <summary>the value of the ship's hull, in credits</summary>

        [Utilities.PublicAPI( "The value of the ship's hull (less modules), in credits" )]
        public long? hullvalue
        {
            get => _hullvalue;
            set
            {
                if (_hullvalue != value)
                {
                    _hullvalue = value ?? 0;
                    OnPropertyChanged();
                }
            }
        }

        private long _hullvalue;

        /// <summary>the value of the ship's hull, in credits</summary>

        [Utilities.PublicAPI( "The value of the ship's modules (less hull), in credits" )]
        public long? modulesvalue
        {
            get => _modulesvalue;
            set
            {
                if (_modulesvalue != value)
                {
                    _modulesvalue = value ?? 0;
                    OnPropertyChanged();
                }
            }
        }

        private long _modulesvalue;

        /// <summary>the value of the ship's rebuy, in credits</summary>
        [Utilities.PublicAPI( "The rebuy value of the ship, in credits" )]
        public long rebuy
        {
            get => _rebuy;
            set { _rebuy = value; OnPropertyChanged(); }
        }
        private long _rebuy;

        /// <summary>the name of this ship</summary>
        [Utilities.PublicAPI( "the name of the ship" )]
        public string name
        {
            get => _name;
            set
            {
                if (_name != value)
                {
                    _name = value;
                    OnPropertyChanged();
                }
            }
        }
        private string _name;

        /// <summary>the model of the ship (Python, Anaconda, Cobra Mk. III, etc.)</summary>
        [Utilities.PublicAPI( "the model of the ship (Cobra Mk III, Fer-de-Lance etc)" )]
        public string model
        {
            get => _model;
            set
            {
                if (_model != value)
                {
                    _model = value;
                    OnPropertyChanged();
                }
            }
        }

        private string _model;

        /// <summary>the identifier of this ship</summary>

        [Utilities.PublicAPI( "the identifier of the ship" )]
        public string ident
        {
            get => _ident;
            set
            {
                if (_ident != value)
                {
                    _ident = value;
                    OnPropertyChanged();
                }
            }
        }

        private string _ident;

        /// <summary>the phonetic name of this ship</summary>

        [JsonProperty("phoneticname")]
        public string phoneticName
        {
            get => _phoneticName;
            set
            {
                if (string.IsNullOrEmpty(value))
                {
                    _phoneticName = null;
                }
                else if (IPA.IsValid(value))
                {
                    OnPropertyChanged();
                    _phoneticName = value;
                }
                OnPropertyChanged();
            }
        }

        /// <summary>The ship's spoken name (rendered using ssml and IPA)</summary>

        [Utilities.PublicAPI( "the name of the ship, using any phonetic pronunciation that has been set and is supported by the current voice" ), JsonIgnore]
        public string phoneticname => SpokenName();

        [JsonIgnore]
        private string _phoneticName;

        /// <summary>the role of this ship</summary>

        [JsonProperty]
        public string roleEDName
        {
            get => Role.edname;
            set
            {
                var rDef = Role.FromEDName(value);
                Role = rDef;
                OnPropertyChanged();
            }
        }

        [JsonIgnore]
        public Role Role
        {
            get => _Role;
            set
            {
                if (_Role != value)
                {
                    _Role = value;
                    OnPropertyChanged();
                }
            }
        }
        private Role _Role = Role.MultiPurpose;

        [Utilities.PublicAPI( "the role of the ship" ), JsonIgnore, Obsolete("Please use localizedName or invariantName")]
        public string role => Role?.localizedName; // This string is made available for Cottle scripts that vary depending on the ship's role. 

        [JsonExtensionData]
        private IDictionary<string, JToken> additionalJsonData;

        [OnDeserialized]
        private void OnDeserialized(StreamingContext context)
        {
            if (Role == null) // legacy shipmonitor JSON
            {
                var roleName = (string)additionalJsonData["role"];
                Role = Role.FromEDName(roleName) ?? Role.FromName(roleName);
            }
            else
            {
                // get the canonical role object for the given EDName
                Role = Role.FromEDName(Role.edname);
            }

            if (EDName is null && model is not null) // legacy shipmonitor JSON may not include EDName or EDID
            {
                var template = ShipDefinitions.FromModel(model);
                EDName ??= template?.EDName;
            }
            additionalJsonData = null;
        }

        /// <summary>
        /// The raw JSON from the companion API for this ship
        /// </summary>
        public string raw
        {
            get => _raw;
            set
            {
                if (_raw != value)
                {
                    _raw = value;
                    OnPropertyChanged();
                }
            }
        }
        private string _raw;
        
        /// <summary>
        /// The wanted/hot status of this ship
        /// </summary>
        [Utilities.PublicAPI( "true if the ship is wanted" ), JsonIgnore]
        public bool hot
        {
            get => _hot;
            set
            {
                if (_hot != value)
                {
                    _hot = value;
                    OnPropertyChanged();
                }
            }
        }

        private bool _hot;

        public Location StoredLocation
        {
            get => _storedLocation;
            set 
            {
                if ( _storedLocation?.systemAddress != value?.systemAddress ||
                     _storedLocation?.marketId != value?.marketId ||
                     _storedLocation?.x != value?.x ||
                     _storedLocation?.y != value?.y ||
                     _storedLocation?.z != value?.z )
                {
                    _storedLocation = value;
                    OnPropertyChanged();
                }
            }
        }
        private Location _storedLocation;

        /// <summary>the name of the system in which this ship is stored; null if the commander is in this ship</summary>
        [ Utilities.PublicAPI( "system in which the ship is stored" ), JsonIgnore ]
        public string starsystem => StoredLocation?.systemName;

        [Obsolete( "Please use 'starsystem' instead"), JsonIgnore ]
        public string system => starsystem; // Legacy Cottle scripts may use `system` rather than `starsystem`. 

        /// <summary>the name of the station in which this ship is stored; null if the commander is in this ship</summary>

        [Utilities.PublicAPI( "station in which the ship is stored" ), JsonIgnore]
        public string station => StoredLocation?.stationName;

        [Utilities.PublicAPI( "market ID of the station in which the ship is stored" ), JsonIgnore]
        public long? marketid => StoredLocation?.marketId;

        [Utilities.PublicAPI( "true if the ship is already in transit" ), JsonIgnore]
        public bool intransit { get; set; }

        [Utilities.PublicAPI( "the price of transferring the ship to the current location" ), JsonIgnore]
        public long? transferprice { get; set; }

        [Utilities.PublicAPI( "the time to transfer ship to current location (0 if in transit), in seconds" ), JsonIgnore]
        public long? transfertime { get; set; }

        [Utilities.PublicAPI ("The distance to the ship in light years" ) ]
        public decimal? distance
        {
            get => _distance;
            set { _distance = value; OnPropertyChanged(); }
        }

        private decimal? _distance;

        [Utilities.PublicAPI( "the last reported health of the hull, from 0 to 100" )]
        public decimal health
        {
            get => _health;
            set { _health = value; OnPropertyChanged(); }
        }
        private decimal _health = 100M;

        [Utilities.PublicAPI( "details of the ship's cargo hatch (this is a Module object)" )]
        public Module cargohatch
        {
            get => _cargohatch;
            set { _cargohatch = value; OnPropertyChanged(); }
        }
        private Module _cargohatch = new();

        [Utilities.PublicAPI( "details of the ship's bulkheads (this is a Module object)" )]
        public Module bulkheads
        {
            get => _bulkheads;
            set { _bulkheads = value; OnPropertyChanged(); }
        }
        private Module _bulkheads = new();

        [Utilities.PublicAPI( "details of the ship's canopy (this is a Module object)" )]
        public Module canopy
        {
            get => _canopy;
            set { _canopy = value; OnPropertyChanged(); }
        }
        private Module _canopy = new();

        [Utilities.PublicAPI( "details of the ship's powerplant (this is a Module object)" )]
        public Module powerplant
        {
            get => _powerplant;
            set { _powerplant = value; OnPropertyChanged(); }
        }
        private Module _powerplant = new();

        [Utilities.PublicAPI( "details of the ship's thrusters (this is a Module object)" )]
        public Module thrusters
        {
            get => _thrusters;
            set { _thrusters = value; OnPropertyChanged(); }
        }
        private Module _thrusters = new();

        [Utilities.PublicAPI( "details of the ship's FSD (this is a Module object)" )]
        public Module frameshiftdrive
        {
            get => _frameshiftdrive;
            set { _frameshiftdrive = value; OnPropertyChanged(); }
        }
        private Module _frameshiftdrive = new();

        [Utilities.PublicAPI( "details of the ship's life support (this is a Module object)" )]
        public Module lifesupport
        {
            get => _lifesupport;
            set { _lifesupport = value; OnPropertyChanged(); }
        }
        private Module _lifesupport = new();

        [Utilities.PublicAPI( "details of the ship's power distributor (this is a Module object)" )]
        public Module powerdistributor
        {
            get => _powerdistributor;
            set { _powerdistributor = value; OnPropertyChanged(); }
        }
        private Module _powerdistributor = new();

        [Utilities.PublicAPI( "details of the ship's sensors (this is a Module object)" )]
        public Module sensors
        {
            get => _sensors;
            set { _sensors = value; OnPropertyChanged(); }
        }
        private Module _sensors = new();

        [Utilities.PublicAPI( "details of the ship's fuel tank (this is a Module object)" )]
        public Module fueltank
        {
            get => _fueltank;
            set { _fueltank = value; OnPropertyChanged(); }
            }
        private Module _fueltank = new();

        [Utilities.PublicAPI( "the ship's hardpoints (this is an array of HardPoint objects)" ), NotNull, ItemNotNull]
        public List<Hardpoint> hardpoints
        {
            get => _hardpoints;
            set { _hardpoints = value ?? []; OnPropertyChanged(); }
        }
        private List<Hardpoint> _hardpoints = [ ];

        [Utilities.PublicAPI( "the ship's internal compartments (this is an array of Compartment objects)" ), NotNull, ItemNotNull]
        public List<Compartment> compartments
        {
            get => _compartments;
            set { _compartments = value ?? []; OnPropertyChanged(); }
        }
        private List<Compartment> _compartments = [ ];

        [Utilities.PublicAPI( "the ship's internal hangars, containing SRV or Fighter 'vehicles' (this is an array of launchbay objects)" ), NotNull, ItemNotNull]
        public List<LaunchBay> launchbays
        {
            get => _launchbays;
            set { _launchbays = value ?? []; OnPropertyChanged(); }
        }
        private List<LaunchBay> _launchbays = [ ];

        [Utilities.PublicAPI( "the capacity of the main fuel tank" ), JsonIgnore] // Core capacity
        public decimal? fueltankcapacity => fueltank?.@class > 0 ? 1 << fueltank?.@class : 0; // Shift operator, equiv to 2^(fueltank.@class), calculated as an integer

        [Utilities.PublicAPI( "the capacity of the main fuel tank plus all secondary fuel tanks" ), JsonIgnore] // Capacity including additional tanks (and excluding the active fuel reservoir)
        public decimal? fueltanktotalcapacity => fueltankcapacity + compartments
            .Where( c => c.module != null )
            .Select( c => c.module )
            .Where( m => m.@class > 0 && m.basename.Contains( "FuelTank", StringComparison.InvariantCultureIgnoreCase ) )
            .Sum( m => 1 << m.@class ); // Calculated using a shift operator (`<<`), equiv to 2^(@class), calculated as an integer )

        public decimal activeFuelReservoirCapacity { get; set; }

        public decimal? fuelInReservoir { get; set; }

        // Ship jump and mass properties

        [Utilities.PublicAPI( "maximum unladen jump range of the ship" )]
        public decimal maxjumprange 
        {
            get => _maxjumprange;
            set
            {
                _maxjumprange = value > 0 ? value : JumpRange(fuelInTanks ?? 0, 0);

                OnPropertyChanged(nameof(maxjumprange));
            }
        }
        private decimal _maxjumprange;

        [JsonIgnore, Obsolete("Please use maxjumprange instead")]
        public decimal maxjump => maxjumprange;

        [ Utilities.PublicAPI( "fuel required for a maximum range jump (excluding synthesis)" ), JsonIgnore]
        public decimal maxfuelperjump => frameshiftdrive?.GetFsdMaxFuelPerJump() ?? 0;

        [JsonIgnore, Obsolete("Please use maxfuelperjump instead")]
        public decimal maxfuel => maxfuelperjump;

        public decimal unladenmass { get; set; }

        public decimal? fuelInTanks
        {
            get => _fuelInTanks;
            set
            {
                _fuelInTanks = value ?? 0;
                maxjumprange = JumpRange( _fuelInTanks, 0 );
            }
        }
        private decimal _fuelInTanks;

        public int cargoCarried { get; set; }

        // Admin

        // The name in Elite: Dangerous' database
        public string EDName { get; set; }

        // The context for the possessive "your" used to describe your ship
        [JsonIgnore] 
        internal string possessiveYour { get; set; } = nameof(Properties.Ship.yourSidewinder); // Default context is a Sidewinder

        public Ship()
        { }

        public Ship( string EDName, Manufacturer Manufacturer, string Model, string possessiveYour, List<Translation> PhoneticModel, LandingPadSize Size, Dictionary<string, int> SpecialtySlotSizes, decimal reservoirFuelTankSize )
        {
            this.EDName = EDName;
            manufacturer = Manufacturer.name;
            model = Model;
            this.possessiveYour = possessiveYour;
            phoneticModel = PhoneticModel;
            this.Size = Size;
            specialtySlotSizes = SpecialtySlotSizes;
            activeFuelReservoirCapacity = reservoirFuelTankSize;
        }

        public override string ToString()
        {
            // This is mostly to help with debugging
            return name ?? $"{Role.localizedName} {model}";
        }

        public string SpokenName(string defaultname = null)
        {
            string result;
            if (!string.IsNullOrWhiteSpace(phoneticName))
            {
                result = "<phoneme alphabet=\"ipa\" ph=\"" + phoneticName + "\">" + name + "</phoneme>";
            }
            else if (!string.IsNullOrWhiteSpace(name))
            {
                result = name;
            }
            else
            {
                result = $"{Properties.Ship.ResourceManager.GetString(possessiveYour) ?? Properties.Ship.your} {(defaultname ?? phoneticmodel) ?? Properties.Ship._ship}";
            }
            return result;
        }

        public string SpokenModel()
        {
            string result;
            if (phoneticModel == null)
            {
                result = model;
            }
            else
            {
                result = "";
                foreach (var item in phoneticModel)
                {
                    result += "<phoneme alphabet=\"ipa\" ph=\"" + item.to + "\">" + item.from + "</phoneme> ";
                }
            }
            return result;
        }

        public string SpokenManufacturer() => Manufacturer.SpokenManufacturer(manufacturer) ?? manufacturer;
        
        public string CoriolisUri(bool beta = false)
        {
            if (raw != null)
            {
                // Generate a Coriolis import URI to retain as much information as possible
                var uri = beta ? "https://beta.coriolis.io/import?" : "https://coriolis.io/import?";

                // Take the ship's JSON, gzip it, then turn it in to base64 and attach it to the base uri
                var bytes = Encoding.UTF8.GetBytes(raw);
                using (var streamIn = new MemoryStream(bytes))
                using (var streamOut = new MemoryStream())
                {
                    using (var gzipStream = new GZipStream(streamOut, CompressionLevel.Optimal, true))
                    {
                        streamIn.CopyTo(gzipStream);
                    }
                    uri += "data=" + Uri.EscapeDataString(Convert.ToBase64String(streamOut.ToArray()));
                }

                // Add the ship's name
                var bn = name ?? $"{Role.localizedName} {model}";
                uri += "&bn=" + Uri.EscapeDataString(bn);

                return uri;
            }
            return null;
        }

        public string EDShipyardUri()
        {
            // Once Coriolis supports POSTing, we can switch to POSTing to https://edsy.org/import

            if (raw != null)
            {
                // Generate an EDShipyard import URI to retain as much information as possible
                var uri = "https://edsy.org/";

                // Take the ship's JSON, gzip it, then turn it in to base64 and attach it to the base uri
                var unescapedraw = raw.Replace(@"\""", @"""");
                var bytes = Encoding.UTF8.GetBytes(unescapedraw);
                using (var streamIn = new MemoryStream(bytes))
                using (var streamOut = new MemoryStream())
                {
                    using (var gzipStream = new GZipStream(streamOut, CompressionLevel.Optimal, true))
                    {
                        streamIn.CopyTo(gzipStream);
                    }
                    uri += "#/I=" + Uri.EscapeDataString(Convert.ToBase64String(streamOut.ToArray()));
                }

                return uri;
            }
            return null;
        }

        /// <summary>
        /// Augment the ship's information from the model
        /// </summary>
        public void Augment()
        {
            var template = ShipDefinitions.FromModel(model);
            if (template != null)
            {
                EDName = template.EDName;
                manufacturer = template.manufacturer;
                possessiveYour = template.possessiveYour;
                phoneticModel = template.phoneticModel;
                Size = template.Size;
                specialtySlotSizes = template.specialtySlotSizes;
                activeFuelReservoirCapacity = template.activeFuelReservoirCapacity;
                Role ??= Role.MultiPurpose;
            }
        }

        public JumpDetail JumpDetails(string type, decimal? fuelInTanksOverride = null, int? cargoCarriedOverride = null)
        {
            var currentFuel = fuelInTanksOverride ?? fuelInTanks ?? 0;
            var cargoTonnage = cargoCarriedOverride ?? cargoCarried;

            if (!string.IsNullOrEmpty(type))
            {
                switch (type)
                {
                    case "next":
                        {
                            currentFuel += fuelInReservoir ?? activeFuelReservoirCapacity;
                            var jumpRange = JumpRange( currentFuel, cargoTonnage );
                            return new JumpDetail(jumpRange, 1);
                        }
                    case "max":
                        {
                            var jumpRange = JumpRange( maxfuelperjump, cargoTonnage );
                            return new JumpDetail(jumpRange, 1);
                        }
                    case "total":
                        {
                            currentFuel += fuelInReservoir ?? activeFuelReservoirCapacity;
                            decimal total = 0;
                            var jumps = 0;
                            while (currentFuel > 0)
                            {
                                total += JumpRange( Math.Min( currentFuel, maxfuelperjump ), cargoTonnage );
                                jumps++;
                                currentFuel -= Math.Min( currentFuel, maxfuelperjump );
                            }
                            return new JumpDetail(total, jumps);
                        }
                    case "full":
                        {
                            currentFuel = ( fueltanktotalcapacity ?? 0 ) + activeFuelReservoirCapacity;
                            decimal total = 0;
                            var jumps = 0;
                            while ( currentFuel > 0)
                            {
                                total += JumpRange( Math.Min( currentFuel, maxfuelperjump ), cargoTonnage );
                                jumps++;
                                currentFuel -= Math.Min( currentFuel, maxfuelperjump );
                            }
                            return new JumpDetail(total, jumps);
                        }
                }
            }
            return null;
        }

        private decimal JumpRange ( decimal currentFuel, int carriedCargo, double boostModifier = 1 )
        {
            if ( frameshiftdrive is null || unladenmass == 0 ) { return 0; }

            var optimalMass = frameshiftdrive.GetFsdOptimalMass();
            var mass = Convert.ToDouble( unladenmass + currentFuel + carriedCargo);
            var fuel = Convert.ToDouble( Math.Min(currentFuel, maxfuelperjump ) );
            var linearConstant = frameshiftdrive.GetFsdRatingConstant();
            var powerConstant = frameshiftdrive.GetFsdPowerConstant();
            var guardianFsdBoosterRange = compartments.FirstOrDefault( c => c.module?.edname.Contains( "Int_GuardianFSDBooster" ) ?? false )?.module?.GetGuardianFSDBoost() ?? 0;

            // If the frame shift drive is a Mark II Overcharge Booster then apply a special adjustment on top of the standard boost modifiers (1.5 for a white dwarf supercharge and 4.0 for a neutron star supercharge)
            if ( boostModifier > 1 && frameshiftdrive.edname.Contains( "OverchargeBooster_Mkii", StringComparison.OrdinalIgnoreCase ) )
            {
                // 2.0 supercharge boost for White Dwarfs.
                // 6.0 supercharge boost for Neutron stars.
                boostModifier = ( 1.6 * boostModifier ) - 0.4;
            }

            return JumpRange( optimalMass, mass, fuel, linearConstant, powerConstant, guardianFsdBoosterRange, boostModifier );
        }

        private static decimal JumpRange ( double optimalMass, double mass, double fuel, double linearConstant, double powerConstant, double guardianFsdBoosterRange, double boostModifier )
        {
            if ( linearConstant == 0 || powerConstant == 0 )
            {
                Logging.Warn("Unable to acquire frameshift drive information required to calculate jump range. Please revisit Outfitting to update your ship's loadout definition.");
                return 0;
            }
            try
            {
                // Calculate our base max range
                var baseMaxRange = optimalMass / mass * Math.Pow( fuel * 1000 / linearConstant, 1 / powerConstant );
                if ( baseMaxRange == 0 ) { return 0; }

                // Return the maximum range with the specified fuel and cargo levels, with a boost modifier if using synthesis or a jet cone boost
                var guardianBoostedMaxRange = ( baseMaxRange + guardianFsdBoosterRange ) / baseMaxRange * optimalMass / mass * Math.Pow( fuel * 1000 / linearConstant, 1 / powerConstant );

                var result = Convert.ToDecimal( guardianBoostedMaxRange * boostModifier );
                return result;
            }
            catch ( Exception e )
            {
                var data = new Dictionary<string, object>
                {
                    [ "exception" ] = e,
                    [ "inputs" ] = new Dictionary<string, object>
                    {
                        [ "optimalMass" ] = optimalMass,
                        [ "mass" ] = mass,
                        [ "fuel" ] = fuel,
                        [ "linearConstant" ] = linearConstant,
                        [ "powerConstant" ] = powerConstant,
                        [ "guardianFsdBoosterRange" ] = guardianFsdBoosterRange,
                        [ "boostModifier" ] = boostModifier
                    }
                };
                Logging.Error( "Failed to calculate jump range", data );
                return 0;
            }
        }

        public static Ship FromShipyardInfo(ShipyardInfoItem item)
        {
            try
            {
                Logging.Debug("Converting ShipyardInfoItem to Ship: ", item);
                var ship = ShipDefinitions.FromEDModel(item.edModel, false);
                if (ship == null)
                {
                    // Unknown ship; report the full object so that we can update the definitions 
                    Logging.Info("Ship definition error: " + item.edModel);

                    // Create a basic ship definition & supplement from the info available 
                    ship = new Ship
                    {
                        EDName = item.edModel
                    };
                }
                ship.value = item.shipPrice;
                return ship;
            }
            catch (Exception ex)
            {
                Logging.Error("Failed to parse ShipyardInfoItem.", ex);
                return null;
            }
        }
        
        /// <summary> Calculates the distance from the specified coordinates to the ship's recorded x, y, and z coordinates </summary>
        public decimal? DistanceLY ( decimal? fromX, decimal? fromY, decimal? fromZ )
        {
            return Functions.StellarDistanceLy( StoredLocation?.x, StoredLocation?.y, StoredLocation?.z, fromX, fromY, fromZ );
        }

        /// <summary> Calculates the distance from the specified coordinates to the ship's recorded x, y, and z coordinates </summary>
        public decimal? DistanceLY ( StarSystem fromStarSystem )
        {
            return Functions.StellarDistanceLy( StoredLocation?.x, StoredLocation?.y, StoredLocation?.z, fromStarSystem?.x, fromStarSystem?.y, fromStarSystem?.z );
        }

        public event PropertyChangedEventHandler PropertyChanged;

        private void OnPropertyChanged([System.Runtime.CompilerServices.CallerMemberName] string propName = null)
        {
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propName));
        }

        [ method: JsonConstructor]
        public class Location (
            string systemName,
            ulong systemAddress,
            decimal? x,
            decimal? y,
            decimal? z,
            string stationName,
            long? marketId )
        {
            public string systemName { get; set; } = systemName;
            public ulong systemAddress { get; } = systemAddress;
            public decimal? x { get; } = x;
            public decimal? y { get; } = y;
            public decimal? z { get; } = z;
            public string stationName { get; set; } = stationName;
            public long? marketId { get; } = marketId;

            // Default constructor

            public Location ( [NotNull] StarSystem starSystem, string stationName, long? marketId ) : this( starSystem.systemname, starSystem.systemAddress, starSystem.x, starSystem.y, starSystem.z, stationName, marketId )
            { }

            public Location ( [NotNull] NavWaypoint waypoint ) : this( waypoint.systemName, waypoint.systemAddress, waypoint.x, waypoint.y, waypoint.z, waypoint.stationName, waypoint.marketID )
            { }
        }
    }
}
