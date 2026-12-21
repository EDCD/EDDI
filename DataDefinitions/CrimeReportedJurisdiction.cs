using Utilities;

namespace EddiDataDefinitions
{
    /// <summary>Amounts and state reported for an offence in one jurisdiction.</summary>
    public class CrimeReportedJurisdiction : CrimeJurisdiction
    {
        [PublicAPI("The fine amount reported for this offence")]
        public long? fine { get; init; }

        [PublicAPI("The bounty amount reported for this offence")]
        public long? bounty { get; init; }

        [PublicAPI("Whether this offence is confirmed in this jurisdiction at the time it is reported")]
        public bool confirmed { get; init; }

        [PublicAPI("Whether this jurisdiction reports you as hostile")]
        public bool hostile { get; init; }
    }
}
