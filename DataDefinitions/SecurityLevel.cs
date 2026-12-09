
namespace EddiDataDefinitions
{
    /// <summary>
    /// Security levels
    /// </summary>
    public class SecurityLevel : ResourceBasedLocalizedEDName<SecurityLevel>
    {
        static SecurityLevel()
        {
            resourceManager = Properties.SecurityLevels.ResourceManager;
            resourceManager.IgnoreCase = true;
            missingEDNameHandler = (edname) => new SecurityLevel(edname);

            Low = new SecurityLevel("$SYSTEM_SECURITY_low;");
            Medium = new SecurityLevel("$SYSTEM_SECURITY_medium;");
            High = new SecurityLevel("$SYSTEM_SECURITY_high;");
            UnPoliced = new SecurityLevel("$GALAXY_MAP_INFO_state_lawless;");
            LowCriminal = new SecurityLevel( "$GALAXY_MAP_SECURITY_low_criminal;" );
            MediumCriminal = new SecurityLevel( "$GALAXY_MAP_SECURITY_medium_criminal;" );
            HighCriminal = new SecurityLevel( "$GALAXY_MAP_SECURITY_high_criminal;" );
        }

        public static readonly SecurityLevel Low;
        public static readonly SecurityLevel Medium;
        public static readonly SecurityLevel High;
        public static readonly SecurityLevel UnPoliced;
        public static readonly SecurityLevel LowCriminal;
        public static readonly SecurityLevel MediumCriminal;
        public static readonly SecurityLevel HighCriminal;

        // dummy used to ensure that the static constructor has run
        public SecurityLevel() : this("")
        { }

        private SecurityLevel(string edname) : base(edname, edname.Replace("$", "").Replace(";", ""))
        { }
    }
}
