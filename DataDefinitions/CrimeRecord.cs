using System;
using Newtonsoft.Json;
using System.Collections.Generic;
using Utilities;

namespace EddiDataDefinitions
{
    public sealed class CrimeRecord
    {
        [PublicAPI("The Journal jurisdiction type")]
        public string type { get; set; }
        [PublicAPI("The raw jurisdiction name")]
        public string name { get; set; }
        [PublicAPI("The localized jurisdiction name, when supplied")]
        public string localizedname { get; set; }
        [PublicAPI("The faction ID, when supplied")]
        public ulong? factionid { get; set; }
        [PublicAPI("The power ID, when supplied")]
        public long? powerid { get; set; }
        [PublicAPI("The Powerplay power object, when the authority name can be resolved"), JsonIgnore]
        public Power Power => type == CrimeJurisdictionType.Power ? Power.FromName(name) : null;
        [PublicAPI("The tracked confirmed fine; excludes unverified imported balances")]
        public long confirmedfine { get; set; }
        [PublicAPI("The tracked confirmed bounty; excludes unverified imported balances")]
        public long confirmedbounty { get; set; }
        [PublicAPI("The tracked unconfirmed fine")]
        public long unconfirmedfine { get; set; }
        [PublicAPI("The tracked unconfirmed bounty")]
        public long unconfirmedbounty { get; set; }
        [PublicAPI("The last reported hostility, not a continuously refreshed state")]
        public bool? hostile { get; set; }
        [PublicAPI("When hostility was last reported")]
        public DateTime? hostilityupdated { get; set; }
        [PublicAPI("The event that supplied the last hostility observation")]
        public string hostilitysource { get; set; }
        [PublicAPI("The last reported tier, including payoff observations; not necessarily the current tier")]
        public int? lastreportedtier { get; set; }
        [PublicAPI("When the tier was last reported")]
        public DateTime? tierupdated { get; set; }
        [PublicAPI("The event that supplied the last tier observation")]
        public string tiersource { get; set; }
        [PublicAPI("Whether this authority needs manual reconciliation")]
        public bool needsreconciliation { get; set; }
        [PublicAPI("The reason reconciliation is needed")]
        public string reconciliationreason { get; set; }
        [PublicAPI("Recorded offences, confirmations, payments, escapes and manual corrections")]
        public List<CrimeLedgerHistory> history { get; set; } = [];
        [JsonIgnore]
        public string DisplayName => localizedname ?? name;
    }

    [Flags]
    public enum PendingCrimeAmount
    {
        None = 0,
        Fine = 1,
        Bounty = 2
    }

    public sealed class CrimeLedgerHistory
    {
        [PublicAPI("The time of this observation or correction")]
        public DateTime timestamp { get; set; }
        [PublicAPI("The source event or Manual correction")]
        public string source { get; set; }
        [PublicAPI("The reported fine amount, absent when not reported")]
        public long? fine { get; set; }
        [PublicAPI("The reported bounty amount, absent when not reported")]
        public long? bounty { get; set; }
        [PublicAPI("Whether this offence was confirmed, when applicable")]
        public bool? confirmed { get; set; }
        [PublicAPI("The raw offence type, when available")]
        public string crimetype { get; set; }
        [PublicAPI("The reported victim, when available")]
        public string victim { get; set; }
        [PublicAPI("The last Journal-reported system for this observation")]
        public string system { get; set; }
        [PublicAPI("The last Journal-reported station for this observation, when available")]
        public string station { get; set; }
        [PublicAPI("The last Journal-reported body for this observation, when available")]
        public string body { get; set; }
        [PublicAPI("The ship ID from Journal context, when available; not proof the offence occurred in that ship")]
        public int? shipid { get; set; }
        [PublicAPI("The raw WasGlobalPayoff value, when available")]
        public int? wasglobalpayoff { get; set; }
        [PublicAPI("The payoff tier cutoff, when available")]
        public int? maxtierpaidoff { get; set; }
        [PublicAPI("The jurisdiction tier reported in this payoff observation, when supplied")]
        public int? crimetier { get; set; }
        [PublicAPI("The hostility reported by this offence, when supplied")]
        public bool? hostile { get; set; }
        [PublicAPI("A description of the adjustment or reconciliation issue")]
        public string note { get; set; }
        // Tracks confirmation candidates across saves. These are accounting metadata, not script fields.
        [JsonProperty(NullValueHandling = NullValueHandling.Ignore)]
        public Guid? sharedoffence { get; set; }
        [JsonProperty(DefaultValueHandling = DefaultValueHandling.Ignore)]
        public PendingCrimeAmount pendingamounts { get; set; }
        [JsonProperty(DefaultValueHandling = DefaultValueHandling.Ignore)]
        public PendingCrimeAmount possibleconfirmations { get; set; }
        [JsonProperty(DefaultValueHandling = DefaultValueHandling.Ignore)]
        public PendingCrimeAmount unmatchedconfirmations { get; set; }

        public long? correctedunconfirmedfine { get; set; }
        public long? correctedunconfirmedbounty { get; set; }
    }

    public sealed class CrimeLedgerState
    {
        public const int CurrentVersion = 2;
        public int version { get; set; } = CurrentVersion;
        public List<CrimeRecord> records { get; set; } = [];
        public List<CrimeLedgerHistory> unverifiedevidence { get; set; } = [];
        public bool historyincomplete { get; set; } = true;
        public string reconciliationreason { get; set; }
        public List<FactionRecord> importedbalances { get; set; } = [];
        public List<FactionRecord> archivedaggregates { get; set; } = [];
        public List<FactionRecord> migrationoriginals { get; set; } = [];
        public bool migrated { get; set; }
    }
}