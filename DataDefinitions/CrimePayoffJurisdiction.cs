using Utilities;

namespace EddiDataDefinitions
{
    /// <summary>Raw jurisdiction data reported by a payoff; payment and remaining-balance semantics are not inferred.</summary>
    public class CrimePayoffJurisdiction : CrimeJurisdiction
    {
        [PublicAPI( "The fine amount paid off in this report, when present. This is not evidence of an additional offence and it may not be a complete balance snapshot" )]
        public long? fine { get; init; }

        [PublicAPI( "The bounty amount paid off in this report, when present. This is not evidence of an additional offence and it may not be a complete balance snapshot" )]
        public long? bounty { get; init; }

        [PublicAPI( "The commander's current crime tier with the reported jurisdiction" )]
        public int? crimetier { get; init; }
    }
}
