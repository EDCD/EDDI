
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
        }

        public static readonly SecurityLevel Low;
        public static readonly SecurityLevel Medium;
        public static readonly SecurityLevel High;
        public static readonly SecurityLevel UnPoliced;

        // dummy used to ensure that the static constructor has run
        public SecurityLevel() : this("")
        { }

        private SecurityLevel(string edname) : base(edname, edname.Replace("$", "").Replace(";", ""))
        { }
    }
}
