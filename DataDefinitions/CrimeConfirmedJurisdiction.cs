using Utilities;

namespace EddiDataDefinitions
{
    /// <summary>Confirmation amounts for a listed jurisdiction; other jurisdictions may be omitted.</summary>
    public class CrimeConfirmedJurisdiction : CrimeJurisdiction
    {
        [PublicAPI( "The fine amount confirmed in this report, when present. This is not evidence of an additional offence and it may not be a complete balance snapshot" )]
        public long? confirmedfine { get; init; }

        [PublicAPI( "The bounty amount confirmed in this report, when present. This is not evidence of an additional offence and it may not be a complete balance snapshot" )]
        public long? confirmedbounty { get; init; }
    }
}
