
using System;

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
        }

        public static readonly SecurityLevel Low = new ("$SYSTEM_SECURITY_low;");
        public static readonly SecurityLevel Medium = new ("$SYSTEM_SECURITY_medium;");
        public static readonly SecurityLevel High = new ("$SYSTEM_SECURITY_high;");
        public static readonly SecurityLevel UnPoliced = new ("$GALAXY_MAP_INFO_state_anarchy;");
        public static readonly SecurityLevel LowCriminal = new ("$GALAXY_MAP_SECURITY_low_criminal;");
        public static readonly SecurityLevel MediumCriminal = new ("$GALAXY_MAP_SECURITY_medium_criminal;");
        public static readonly SecurityLevel HighCriminal = new ("$GALAXY_MAP_SECURITY_high_criminal;");

        // dummy used to ensure that the static constructor has run
        public SecurityLevel () : this("")
        { }

        private SecurityLevel(string edname) : base(edname, edname.Replace("$", "").Replace(";", ""))
        { }

        new public static SecurityLevel FromEDName ( string from )
        {
            if ( from is null ) { return UnPoliced; }

            // Replace obsolete legacy security levels "None" and "Lawless"
            var tidiedFrom = from
                .Replace("None", "$GALAXY_MAP_INFO_state_anarchy;", StringComparison.InvariantCultureIgnoreCase)
                .Replace("$GALAXY_MAP_INFO_state_lawless;", "$GALAXY_MAP_INFO_state_anarchy;", StringComparison.InvariantCultureIgnoreCase);
            return ResourceBasedLocalizedEDName<SecurityLevel>.FromEDName( tidiedFrom );
        }
    }
}
