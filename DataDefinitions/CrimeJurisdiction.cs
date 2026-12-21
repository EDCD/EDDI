using Utilities;

namespace EddiDataDefinitions
{
    /// <summary>Identity shared by event-specific crime jurisdiction reports.</summary>
    public abstract class CrimeJurisdiction
    {
        [PublicAPI( "The jurisdiction type, such as 'Faction' or 'Power'" )]
        public string type { get; init; }

        [PublicAPI( "The jurisdiction name" )]
        public string name { get; init; }

        [PublicAPI( "The localized jurisdiction name, when provided" )]
        public string localizedname { get; init; }

        [PublicAPI( "The faction ID, when reported" )]
        public ulong? factionid { get; init; }

        [PublicAPI( "The powerplay power ID, when reported" )]
        public long? powerid { get; init; }

        [PublicAPI( "The powerplay power, as an object" )]
        public Power Power => powerid is null ? null : Power.FromName( name );

    }
    /// <summary>Canonical Journal authority codes. Localized labels must not replace these values.</summary>
    public static class CrimeJurisdictionType
    {
        public const string Faction = "Faction";
        public const string Power = "Power";
        public const string PilotsFederation = "PilotsFederation";
        public const string Unknown = "Unknown";
    }
}
