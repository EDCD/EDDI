using EddiConfigService;
using EddiConfigService.Configurations;
using EddiCore;
using EddiDataDefinitions;
using EddiEvents;
using Newtonsoft.Json.Linq;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Threading;
using Utilities;

[assembly: InternalsVisibleTo( "Tests" )]
namespace EddiCrimeMonitor
{
    /**
     * Monitor claims, fines, and bounties for the current ship
     */
    public class CrimeMonitor : IEddiMonitor
    {
        // Combat bond award journals carry base values; the Transactions panel shows boosted voucher values.
        // Ship bond samples vary, so this remains a fallback estimate until the missing condition is identified.
        private const decimal HiddenShipCombatBondVoucherMultiplier = 2.85M;
        private const decimal HiddenOnFootCombatBondVoucherMultiplier = 4.2486M;

        // Observable collection for us to handle changes
        public ObservableCollection<FactionRecord> criminalrecord { get; }
        private long claims => criminalrecord.Sum(r => r.claims);
        private Dictionary<string, string> homeSystems;
        private DateTime updateDat;
        internal string ClaimsReviewTrigger { get; private set; }
        private Power pledgedPower = Power.None;

        private Power currentSystemPower = Power.None;
        public readonly List<Target> shipTargets = [ ];
        private readonly HashSet<Target> unresolvedTargetFactions = [ ];
        private readonly HashSet<Target> targetFactionLookupsInProgress = [ ];

        internal static readonly object recordLock = new();
        public event EventHandler RecordUpdatedEvent;

        internal decimal? PowerplayBountyBonus { get; private set; }
        internal decimal? PowerplayCrimeReduction { get; private set; }
        internal int PledgedPowerRank { get; private set; }

        public string MonitorName()
        {
            return "Crime monitor";
        }

        public string LocalizedMonitorName()
        {
            return Properties.CrimeMonitor.crime_monitor_name;
        }

        public string MonitorDescription()
        {
            return Properties.CrimeMonitor.crime_monitor_desc;
        }

        public bool IsRequired()
        {
            return false;
        }

        public CrimeMonitor()
        {
            criminalrecord = [ ];
            homeSystems = new Dictionary<string, string>();
            BindingOperations.CollectionRegistering += Record_CollectionRegistering;
            initializeCrimeMonitor();
        }

        private void initializeCrimeMonitor(CrimeMonitorConfiguration configuration = null)
        {
            readRecord(configuration);
            Logging.Info($"Initialized {MonitorName()}");
        }

        private void Record_CollectionRegistering(object sender, CollectionRegisteringEventArgs e)
        {
            if (Application.Current != null)
            {
                // Synchronize this collection between threads
                BindingOperations.EnableCollectionSynchronization(criminalrecord, recordLock);
            }
            else
            {
                // If started from VoiceAttack, the dispatcher is on a different thread. Invoke synchronization there.
                Dispatcher.CurrentDispatcher.Invoke(() => { BindingOperations.EnableCollectionSynchronization(criminalrecord, recordLock); });
            }
        }

        public bool NeedsStart()
        {
            // We don't actively do anything, just listen to events
            return false;
        }

        public void Start()
        {
        }

        public void Stop()
        {
        }

        public void Reload()
        {
            readRecord();
            Logging.Info($"Reloaded {MonitorName()}");
        }

        public UserControl ConfigurationTabItem()
        {
            return new ConfigurationWindow();
        }

        public Task HandleProfileAsync(JObject profile)
        {
            return Task.CompletedTask;
        }

        public Task HandleStatusAsync ( Status status )
        {
            return Task.CompletedTask;
        }
        
        public Task PostHandleAsync ( Event @event )
        {
            if ( @event is ShipSwappedEvent )
            {
                postHandleShipSwappedEventAsync().SafeFireAndForget( ex => Logging.Error( ex.Message, ex ) );
            }
            else if ( @event is ShipTargetedEvent targetedEvent )
            {
                postHandleShipTargetedEventAsync( targetedEvent ).SafeFireAndForget( ex => Logging.Error( ex.Message, ex ) );
            }
            
            return Task.CompletedTask;
        }

        private async Task postHandleShipSwappedEventAsync()
        {
            // Update stations in minor faction records asynchronously
            List<FactionRecord> records;
            lock ( recordLock )
            {
                records = criminalrecord.ToList();
            }

            foreach ( var record in records )
            {
                var Allegiance = Superpower.FromNameOrEdName(record.faction);
                if ( Allegiance is null )
                {
                    var factionStation = await GetFactionStationAsync( record.system ).ConfigureAwait(false);
                    lock ( recordLock )
                    {
                        record.station = factionStation;
                    }
                }
            }
        }

        internal async Task postHandleShipTargetedEventAsync ( ShipTargetedEvent @event )
        {
            // Unnamed contacts cannot be matched reliably across scan updates.
            if ( !@event.targetlocked || string.IsNullOrWhiteSpace( @event.name ) )
            {
                return;
            }

            Target target;
            string factionToFetch = null;
            lock ( recordLock )
            {
                target = shipTargets.FirstOrDefault( t => t.name == @event.name &&
                    ( @event.ship == null || t.ship == null || t.ship == @event.ship ) );
                if ( target == null )
                {
                    target = new Target( @event.name, @event.CombatRank, @event.ship );
                    shipTargets.Add( target );
                }

                target.ship = @event.ship ?? target.ship;
                target.CombatRank = @event.CombatRank ?? target.CombatRank;
                if ( @event.faction != null && @event.faction != target.faction )
                {
                    target.faction = @event.faction;
                    target.Allegiance = null;
                    unresolvedTargetFactions.Add( target );
                }
                // Retry unresolved faction data on subsequent scans, without overlapping requests.
                // Target.Allegiance can come from its power even when the faction lookup failed.
                if ( unresolvedTargetFactions.Contains( target ) && targetFactionLookupsInProgress.Add( target ) )
                {
                    factionToFetch = target.faction;
                }
                // Scan stages describe progress; update whichever fields the journal actually supplies.
                target.Power = @event.Power ?? target.Power;
                target.LegalStatus = @event.LegalStatus ?? target.LegalStatus;
                target.globalfine = @event.globalfine ?? target.globalfine;
                target.globalbounty = @event.globalbounty ?? target.globalbounty;
                target.localfactionfine = @event.localfactionfine ?? target.localfactionfine;
                target.localfactionbounty = @event.localfactionbounty ?? target.localfactionbounty;
                target.localpowerfine = @event.localpowerfine ?? target.localpowerfine;
                target.localpowerbounty = @event.localpowerbounty ?? target.localpowerbounty;
            }

            if ( factionToFetch != null )
            {
                try
                {
                    var allegiance = (await EDDI.Instance.DataProvider.FetchFactionByNameAsync( factionToFetch ).ConfigureAwait(false))?.Allegiance;
                    lock ( recordLock )
                    {
                        if ( shipTargets.Contains( target ) && target.faction == factionToFetch && allegiance != null )
                        {
                            target.Allegiance = allegiance;
                            unresolvedTargetFactions.Remove( target );
                        }
                    }
                }
                finally
                {
                    lock ( recordLock )
                    {
                        targetFactionLookupsInProgress.Remove( target );
                    }
                }
            }
        }

        public async Task PreHandleAsync(Event @event)
        {
            // Handle the events that we care about
            if (@event is LocationEvent locationEvent)
            {
                handleLocationEvent(locationEvent);
            }
            else if (@event is DockedEvent dockedEvent)
            {
                handleDockedEvent(dockedEvent);
            }
            else if (@event is JumpedEvent jumpedEvent)
            {
                handleJumpedEvent(jumpedEvent);
            }
            else if (@event is PowerplayEvent powerplayEvent)
            {
                handlePowerplayEvent(powerplayEvent);
            }
            else if (@event is PowerRankEvent powerRankEvent)
            {
                handlePowerRankEvent(powerRankEvent);
            }
            else if (@event is PowerMeritsEvent powerMeritsEvent)
            {
                handlePowerMeritsEvent(powerMeritsEvent);
            }
            else if (@event is PowerJoinedEvent powerJoinedEvent)
            {
                handlePowerJoinedEvent(powerJoinedEvent);
            }
            else if (@event is PowerLeftEvent powerLeftEvent)
            {
                handlePowerLeftEvent(powerLeftEvent);
            }
            else if (@event is BondAwardedEvent awardedEvent)
            {
                await handleBondAwardedEventAsync(awardedEvent).ConfigureAwait( false );
            }
            else if (@event is BondRedeemedEvent redeemedEvent)
            {
                handleBondRedeemedEvent(redeemedEvent);
            }
            else if (@event is BountyAwardedEvent bountyAwardedEvent)
            {
                await handleBountyAwardedEventAsync(bountyAwardedEvent).ConfigureAwait( false );
            }
            else if (@event is BountyRedeemedEvent bountyRedeemedEvent)
            {
                handleBountyRedeemedEvent(bountyRedeemedEvent);
            }
            else if (@event is RespawnedEvent respawnEvent)
            {
                handleRespawnedEvent(respawnEvent);
            }
        }

        private void handleDockedEvent(DockedEvent @event)
        {
            if (@event.timestamp > updateDat || (@event.timestamp == updateDat && !@event.fromLoad))
            {
                updateDat = @event.timestamp;
                _handleDockedEvent(@event);
            }
        }

        internal void _handleDockedEvent(DockedEvent _)
        {
            UpdateCrimeValueModifiers();
        }

        private void handleLocationEvent(LocationEvent @event)
        {
            if (@event.timestamp > updateDat || (@event.timestamp == updateDat && !@event.fromLoad))
            {
                updateDat = @event.timestamp;
                _handleLocationEvent(@event);
                writeRecord();
            }
        }

        internal void _handleLocationEvent(LocationEvent @event)
        {
            currentSystemPower = @event.Power ?? Power.None;
            UpdateCrimeValueModifiers();
        }

        private void handleJumpedEvent(JumpedEvent @event)
        {
            if (@event.timestamp > updateDat || (@event.timestamp == updateDat && !@event.fromLoad))
            {
                updateDat = @event.timestamp;
                _handleJumpedEvent(@event);
                writeRecord();
            }
        }

        internal void _handleJumpedEvent()
        {
            lock ( recordLock )
            {
                shipTargets.Clear();
                unresolvedTargetFactions.Clear();
                targetFactionLookupsInProgress.Clear();
            }
        }

        internal void _handleJumpedEvent(JumpedEvent @event)
        {
            currentSystemPower = @event.Power ?? Power.None;
            _handleJumpedEvent();
            UpdateCrimeValueModifiers();
        }

        private void handlePowerplayEvent(PowerplayEvent @event)
        {
            pledgedPower = @event.Power ?? Power.None;
            PledgedPowerRank = @event.rank;
            UpdateCrimeValueModifiers();
            RaiseOnUIThread(RecordUpdatedEvent, criminalrecord);
        }

        private void handlePowerRankEvent(PowerRankEvent @event)
        {
            pledgedPower = @event.Power ?? Power.None;
            PledgedPowerRank = @event.rank;
            UpdateCrimeValueModifiers();
            RaiseOnUIThread(RecordUpdatedEvent, criminalrecord);
        }

        private void handlePowerMeritsEvent(PowerMeritsEvent @event)
        {
            pledgedPower = @event.Power ?? Power.None;
            UpdateCrimeValueModifiers();
            RaiseOnUIThread(RecordUpdatedEvent, criminalrecord);
        }

        private void handlePowerJoinedEvent(PowerJoinedEvent @event)
        {
            pledgedPower = @event.Power ?? Power.None;
            PledgedPowerRank = 0;
            UpdateCrimeValueModifiers();
            RaiseOnUIThread(RecordUpdatedEvent, criminalrecord);
        }

        private void handlePowerLeftEvent(PowerLeftEvent _)
        {
            pledgedPower = Power.None;
            PledgedPowerRank = 0;
            UpdateCrimeValueModifiers();
            RaiseOnUIThread(RecordUpdatedEvent, criminalrecord);
        }

        private void LoadPowerplayContext()
        {
            var commanderConfiguration = ConfigService.Instance.commanderConfiguration;
            pledgedPower = commanderConfiguration.Power ?? Power.None;
            PledgedPowerRank = commanderConfiguration.powerRank;

            var currentSystem = EDDI.Instance.GameState.CurrentStarSystem;
            currentSystemPower = currentSystem?.Power ?? Power.None;
        }

        private void UpdateCrimeValueModifiers()
        {
            UpdateFinalClaimValues();
            UpdatePowerplayBountyReduction();
        }

        private void UpdateFinalClaimValues()
        {
            var bonus = GetActivePowerplayBountyVoucherBonus();
            lock ( recordLock )
            {
                foreach ( var record in criminalrecord )
                {
                    var finalBountyClaims = record.basebountyclaims > 0
                        ? EstimateRecordBountyClaims( record, bonus )
                        : (long?)null;
                    record.UpdateFinalClaimValues(
                        EstimateRecordClaims( record, bonus ),
                        finalBountyClaims );
                }
            }

            PowerplayBountyBonus = bonus;
        }

        private void UpdatePowerplayBountyReduction()
        {
            if ( pledgedPower is null || pledgedPower == Power.None ||
                 currentSystemPower is null || currentSystemPower == Power.None ||
                 !string.Equals( pledgedPower.edname, currentSystemPower.edname, StringComparison.OrdinalIgnoreCase ) ||
                 !PowerplayBountyReduction.TryGetReduction( pledgedPower, PledgedPowerRank, out var reduction ) )
            {
                PowerplayCrimeReduction = null;
                return;
            }

            PowerplayCrimeReduction = reduction;
        }

        private async Task handleBondAwardedEventAsync(BondAwardedEvent @event)
        {
            if (@event.timestamp > updateDat || (@event.timestamp == updateDat && !@event.fromLoad))
            {
                updateDat = @event.timestamp;
                await _handleBondAwardedEventAsync(@event).ConfigureAwait(false);
                writeRecord();
            }
        }

        internal async Task _handleBondAwardedEventAsync(BondAwardedEvent @event)
        {
            var currentSystem = EDDI.Instance.GameState.CurrentStarSystem?.systemname;

            // Get the victim faction data
            var faction = await EDDI.Instance.DataProvider.FetchFactionByNameAsync( @event.victimfaction ).ConfigureAwait(false);

            var report = new FactionReport(@event.timestamp, false, Crime.None, currentSystem, @event.reward)
            {
                claimtype = FactionReport.BondClaimType,
                claimvehicle = EDDI.Instance.GameState.Vehicle,
                station = EDDI.Instance.GameState.CurrentStation?.name,
                body = EDDI.Instance.GameState.CurrentStellarBody?.bodyname,
                victim = @event.victimfaction,
                victimAllegiance = (faction?.Allegiance ?? Superpower.None).invariantName
            };

            var record = GetRecordWithFaction(@event.awardingfaction) 
                ?? await AddRecordAsync(@event.awardingfaction).ConfigureAwait(false);
            record.factionReports.Add(report);
            record.baseclaims += @event.reward;
            UpdateCrimeValueModifiers();
        }

        private void handleBondRedeemedEvent(BondRedeemedEvent @event)
        {
            if (@event.timestamp > updateDat || (@event.timestamp == updateDat && !@event.fromLoad))
            {
                updateDat = @event.timestamp;
                if (_handleBondRedeemedEvent(@event))
                {
                    writeRecord();
                }
            }
        }

        internal bool _handleBondRedeemedEvent(BondRedeemedEvent @event)
        {
            return RedeemClaimRewards(
                @event.rewards,
                @event.brokerpercentage,
                r => !r.bounty && r.crimeDef == Crime.None && r.claimtype == FactionReport.BondClaimType,
                r => r.bondsAmount,
                true );
        }

        private async Task handleBountyAwardedEventAsync(BountyAwardedEvent @event)
        {
            if (@event.timestamp > updateDat || (@event.timestamp == updateDat && !@event.fromLoad))
            {
                updateDat = @event.timestamp;
                await _handleBountyAwardedEventAsync(@event).ConfigureAwait(false);
                writeRecord();
            }
        }

        internal async Task _handleBountyAwardedEventAsync(BountyAwardedEvent @event)
        {
            var currentSystem = EDDI.Instance.GameState.CurrentStarSystem;

            // Get the victim faction data
            var faction = await EDDI.Instance.DataProvider.FetchFactionByNameAsync( @event.faction ).ConfigureAwait(false);

            foreach (var reward in @event.rewards.ToList())
            {
                var amount = reward.amount;
                var report = new FactionReport(@event.timestamp, true, Crime.None, currentSystem?.systemname, amount)
                {
                    claimtype = FactionReport.BountyClaimType,
                    station = EDDI.Instance.GameState.CurrentStation?.name,
                    body = EDDI.Instance.GameState.CurrentStellarBody?.bodyname,
                    victim = @event.faction,
                    victimAllegiance = (faction?.Allegiance ?? Superpower.None).invariantName
                };

                var record = GetRecordWithFaction(reward.faction) 
                    ?? await AddRecordAsync(reward.faction).ConfigureAwait(false);
                record.factionReports.Add(report);
                record.baseclaims += amount;
            }
            UpdateCrimeValueModifiers();
        }

        private void handleBountyRedeemedEvent(BountyRedeemedEvent @event)
        {
            if (@event.timestamp > updateDat || (@event.timestamp == updateDat && !@event.fromLoad))
            {
                updateDat = @event.timestamp;
                if (_handleBountyRedeemedEvent(@event))
                {
                    writeRecord();
                }
            }
        }

        internal bool _handleBountyRedeemedEvent(BountyRedeemedEvent @event)
        {
            return RedeemClaimRewards(
                @event.rewards,
                @event.brokerpercentage,
                r => r.bounty && r.crimeDef == Crime.None && r.claimtype == FactionReport.BountyClaimType,
                r => r.bountiesAmount );
        }

        private bool RedeemClaimRewards (
            IEnumerable<Reward> rewards,
            decimal? brokerpercentage,
            Func<FactionReport, bool> reportSelector,
            Func<FactionRecord, long> recordAmountSelector,
            bool restrictFallbackToSystemFactions = false )
        {
            var update = false;
            foreach ( var reward in rewards.ToList() )
            {
                var amount = AmountBeforeRedeemBrokerFee( reward.amount, brokerpercentage );
                var record = FindClaimRedemptionRecord( reward.faction, amount, recordAmountSelector, restrictFallbackToSystemFactions );
                if ( record != null )
                {
                    update |= RemoveClaimReports( record, amount, reportSelector );
                }
            }
            return update;
        }

        private FactionRecord FindClaimRedemptionRecord (
            string faction,
            long amount,
            Func<FactionRecord, long> recordAmountSelector,
            bool restrictFallbackToSystemFactions )
        {
            if ( !string.IsNullOrEmpty( faction ) )
            {
                return GetRecordWithFaction( faction );
            }

            var systemFactions = restrictFallbackToSystemFactions
                ? EDDI.Instance.GameState.CurrentStarSystem?.factions?.Select( f => f.name ).ToList()
                : null;

            lock ( recordLock )
            {
                return criminalrecord
                    .Where( r => !restrictFallbackToSystemFactions || (systemFactions?.Contains( r.faction ) ?? false) )
                    .FirstOrDefault( r => recordAmountSelector( r ) == amount );
            }
        }

        private bool RemoveClaimReports ( FactionRecord record, long amount, Func<FactionReport, bool> reportSelector )
        {
            var reports = record.factionReports.Where( reportSelector ).ToList();
            if ( reports.Count == 0 )
            {
                return false;
            }

            var removedAmount = reports.Sum( ReportBaseAmount );
            if ( removedAmount < amount )
            {
                var report = record.factionReports.FirstOrDefault( r => r.crimeDef == Crime.Claim );
                if ( report != null )
                {
                    var discrepancyAmount = Math.Min( amount - removedAmount, ReportBaseAmount( report ) );
                    report.amount -= discrepancyAmount;
                    removedAmount += discrepancyAmount;
                    if ( report.amount == 0 ) { reports.Add( report ); }
                }
            }

            record.factionReports = record.factionReports.Except( reports ).ToList();
            record.baseclaims -= Math.Min( removedAmount, record.baseclaims );
            RemoveRecordIfEmpty( record );
            UpdateCrimeValueModifiers();
            return true;
        }

        private static long AmountBeforeRedeemBrokerFee(long amount, decimal? brokerpercentage)
        {
            var multiplier = (100 - (brokerpercentage ?? 0)) / 100;
            return multiplier <= 0
                ? amount
                : Convert.ToInt64(Math.Ceiling(amount / multiplier));
        }

        private decimal? GetActivePowerplayBountyVoucherBonus()
        {
            return pledgedPower is null || pledgedPower == Power.None ||
                   currentSystemPower is null || currentSystemPower == Power.None ||
                   !string.Equals( pledgedPower.edname, currentSystemPower.edname, StringComparison.OrdinalIgnoreCase ) ||
                   !PowerplayBountyVoucherBonus.TryGetBonus( pledgedPower, PledgedPowerRank, out var bonus )
                ? null
                : bonus;
        }

        private static long EstimateRecordClaims ( FactionRecord record, decimal? bountyVoucherBonus )
        {
            if ( record is null )
            {
                return 0;
            }

            var claimReports = record.factionReports
                .Where( r => r.crimeDef == Crime.None || r.crimeDef == Crime.Claim )
                .ToList();
            if ( claimReports.Count == 0 )
            {
                return record.baseclaims;
            }

            var discrepancyClaims = claimReports
                .Where( r => r.crimeDef == Crime.Claim )
                .Sum( ReportBaseAmount );

            return EstimateRecordBondClaims( record ) +
                   EstimateRecordBountyClaims( record, bountyVoucherBonus ) +
                   discrepancyClaims;
        }

        private static long EstimateRecordBondClaims ( FactionRecord record )
        {
            return record?.bondsAwarded.Sum( EstimateBondVoucherValue ) ?? 0;
        }

        private static long EstimateRecordBountyClaims ( FactionRecord record, decimal? bountyVoucherBonus )
        {
            return record?.bountiesAwarded.Sum( r => EstimateBountyVoucherValue( ReportBaseAmount( r ), bountyVoucherBonus ) ) ?? 0;
        }

        private static long EstimateBondVoucherValue ( FactionReport report )
        {
            var multiplier = IsOnFootBondReport( report )
                ? HiddenOnFootCombatBondVoucherMultiplier
                : HiddenShipCombatBondVoucherMultiplier;

            return Convert.ToInt64( Math.Round( ReportBaseAmount( report ) * multiplier, MidpointRounding.AwayFromZero ) );
        }

        private static bool IsOnFootBondReport ( FactionReport report )
        {
            return string.Equals( report?.claimvehicle, Constants.VEHICLE_LEGS, StringComparison.OrdinalIgnoreCase );
        }

        private static long EstimateBountyVoucherValue ( long amount, decimal? bountyVoucherBonus )
        {
            return bountyVoucherBonus is > 0
                ? PowerplayBountyVoucherBonus.ApplyBonus( amount, bountyVoucherBonus.Value )
                : amount;
        }

        private static long ReportBaseAmount ( FactionReport report )
        {
            return report?.amount ?? 0;
        }

        private void handleRespawnedEvent(RespawnedEvent @event)
        {
            lock (recordLock)
            {
                if (@event.trigger is not ("rebuy" or "recover" or "rejoin" or "handin") ||
                    @event.timestamp < updateDat || (@event.timestamp == updateDat && @event.fromLoad) ||
                    !criminalrecord.Any(record => record.claims != 0))
                {
                    return;
                }

                updateDat = @event.timestamp;
                ClaimsReviewTrigger = @event.trigger;
            }
            writeRecord();
        }

        internal void MarkClaimsReviewed()
        {
            lock (recordLock)
            {
                ClaimsReviewTrigger = null;
            }
            writeRecord();
        }

        private static FactionRecord ProjectClaimRecord(FactionRecord record)
        {
            var projection = new FactionRecord(record.faction)
            {
                Allegiance = record.Allegiance,
                system = record.system,
                station = record.station,
                baseclaims = record.baseclaims,
                factionSystems = record.factionSystems.ToList(),
                factionReports = record.factionReports
                    .Where(IsClaimReport)
                    .Select(report => new FactionReport(report))
                    .ToList()
            };
            projection.UpdateFinalClaimValues(record.claims, record.bountyclaims);
            return projection;
        }

        private static bool IsClaimReport(FactionReport report) =>
            report.crimeDef == Crime.None || report.crimeDef == Crime.Claim;

        [PublicAPI( "Whether the Crime Monitor can report current fines and bounties." )]
        public static RuntimeVariableDefinition LiabilityTrackingAvailableVariable => new( "liabilitytrackingavailable", typeof(bool) );

        [PublicAPI( "The redeployment option that prompted review of tracked claims, if any." )]
        public static RuntimeVariableDefinition ClaimsReviewTriggerVariable => new( "claimsreviewtrigger", typeof(string) );

        [PublicAPI( "A list of claims by faction. Liability fields are placeholders when liabilitytrackingavailable is false." )]
        public static RuntimeVariableDefinition CriminalRecordVariable => new( "criminalrecord", typeof(List<FactionRecord>) );

        [PublicAPI( "The total value of outstanding bounty claims." )]
        public static RuntimeVariableDefinition ClaimsVariable => new( "claims", typeof(long) );

        [PublicAPI( "The total value of outstanding fines, available only when liabilitytrackingavailable is true." )]
        public static RuntimeVariableDefinition FinesVariable => new( "fines", typeof(long) );

        [PublicAPI( "The total value of outstanding bounties, available only when liabilitytrackingavailable is true." )]
        public static RuntimeVariableDefinition BountiesVariable => new( "bounties", typeof(long) );

        [PublicAPI( "The Powerplay bounty claim bonus currently available, if any." )]
        public static RuntimeVariableDefinition PowerplayBountyBonusVariable => new( "powerplaybountybonus", typeof(decimal?) );

        [PublicAPI( "The Powerplay crime reduction currently available, if any." )]
        public static RuntimeVariableDefinition PowerplayCrimeReductionVariable => new( "powerplaycrimereduction", typeof(decimal?) );

        [PublicAPI( "A list of recently targeted ships." )]
        public static RuntimeVariableDefinition ShipTargetsVariable => new( "shiptargets", typeof(List<Target>) );

        public IReadOnlyList<RuntimeVariableDeclaration> GetVariableDeclarations () =>
            RuntimeVariableDefinitionExtensions.DiscoverDeclarations( typeof(CrimeMonitor) );

        public IReadOnlyList<RuntimeVariableValue> GetVariableValues ()
        {
            UpdateCrimeValueModifiers();
            lock ( recordLock )
            {
                return
                [
                    CriminalRecordVariable.WithValue( criminalrecord.Where(record => record.claims != 0).Select(ProjectClaimRecord).ToList() ),
                    LiabilityTrackingAvailableVariable.WithValue( false ),
                    ClaimsReviewTriggerVariable.WithValue( ClaimsReviewTrigger ),
                    ClaimsVariable.WithValue( claims ),
                    FinesVariable.WithValue( null ),
                    BountiesVariable.WithValue( null ),
                    PowerplayBountyBonusVariable.WithValue( PowerplayBountyBonus ),
                    PowerplayCrimeReductionVariable.WithValue( PowerplayCrimeReduction ),
                    ShipTargetsVariable.WithValue( shipTargets.ToList() )
                ];
            }
        }

        public void writeRecord()
        {
            lock (recordLock)
            {
                UpdateCrimeValueModifiers();

                // Write criminal configuration with current criminal record
                var configuration = new CrimeMonitorConfiguration()
                {
                    criminalrecord = criminalrecord,
                    homeSystems = homeSystems,
                    updatedat = updateDat,
                    claimsReviewTrigger = ClaimsReviewTrigger
                };
                ConfigService.Instance.crimeMonitorConfiguration = configuration;
            }
            // Make sure the UI is up to date
            RaiseOnUIThread(RecordUpdatedEvent, criminalrecord);
        }

        public void readRecord(CrimeMonitorConfiguration configuration = null)
        {
            lock (recordLock)
            {
                // Obtain current criminal record from configuration
                configuration ??= ConfigService.Instance.crimeMonitorConfiguration;
                homeSystems = configuration.homeSystems;
                updateDat = configuration.updatedat;
                ClaimsReviewTrigger = configuration.claimsReviewTrigger;
                LoadPowerplayContext();

                // Build a new criminal record
                var records = configuration.criminalrecord.OrderBy(c => c.faction).ToList();
                criminalrecord.Clear();
                foreach (var record in records)
                {
                    criminalrecord.Add(record);
                }
                UpdateCrimeValueModifiers();
            }
        }

        private async Task<FactionRecord> AddRecordAsync(string faction)
        {
            if (faction == null) { return null; }

            var record = new FactionRecord(faction);
            var Allegiance = Superpower.FromNameOrEdName(faction);
            if (Allegiance == null)
            {
                await GetFactionDataAsync(record).ConfigureAwait(false);
            }
            else
            {
                record.Allegiance = Allegiance;
            }

            lock (recordLock)
            {
                criminalrecord.Add(record);
            }
            return record;
        }

        private void RemoveRecordIfEmpty(FactionRecord record)
        {
            if (record.baseclaims == 0 && record.factionReports.Count == 0 && !record.HasSavedLiabilities)
            {
                criminalrecord.Remove(record);
            }
        }

        internal void RemoveClaims(FactionRecord record)
        {
            lock (recordLock)
            {
                record.factionReports.RemoveAll(IsClaimReport);
                record.baseclaims = 0;
                RemoveRecordIfEmpty(record);
            }
            writeRecord();
        }

        private FactionRecord GetRecordWithFaction(string faction)
        {
            if (faction == null) { return null; }
            lock (recordLock)
            {
                return criminalrecord.FirstOrDefault(c =>
                    string.Equals(c.faction, faction, StringComparison.InvariantCultureIgnoreCase));
            }
        }

        public async Task GetFactionDataAsync(FactionRecord record, string homeSystem = null)
        {
            if (record == null || string.IsNullOrEmpty(record.faction) || record.faction == Properties.CrimeMonitor.blank_faction) { return; }

            // Get the faction and set faction record values
            var faction = await EDDI.Instance.DataProvider.FetchFactionByNameAsync( record.faction ).ConfigureAwait(false);
            record.Allegiance = faction?.Allegiance ?? Superpower.None;

            // Check faction with archived home systems
            if (homeSystems.TryGetValue(record.faction, out var factionHomeSystem))
            {
                record.system = factionHomeSystem;
                record.station = await GetFactionStationAsync(factionHomeSystem).ConfigureAwait(false);
                return;
            }

            if (faction != null && faction.presences.Count > 0 )
            {
                var factionSystems = faction.presences
                    .OrderByDescending(p => p.influence)
                    .Select(p => p.systemName).ToList();
                record.factionSystems = factionSystems;

                // If 'home system' is desiginated, check if system is part of faction presence
                if (homeSystem != null && factionSystems.Contains(homeSystem))
                {
                    record.system = homeSystem;
                    record.station = await GetFactionStationAsync(homeSystem).ConfigureAwait(false);
                    if (FindHomeSystem(record.faction, factionSystems) == null && !homeSystems.ContainsKey(record.faction))
                    {
                        // Save home system if not part of faction name and not previously saved
                        homeSystems.Add(record.faction, homeSystem);
                    }
                    return;
                }

                // Find 'home system' by matching faction name with presence and check for qualifying station
                homeSystem = FindHomeSystem(record.faction, factionSystems);
                if (homeSystem != null)
                {
                    var factionStation = await GetFactionStationAsync(homeSystem).ConfigureAwait(false);

                    // Station found meeting game/user requirements
                    if (factionStation != null)
                    {
                        record.system = homeSystem;
                        record.station = factionStation;
                        return;
                    }
                }

                // Check faction presences, by order of influence, for qualifying station
                foreach (var system in factionSystems)
                {
                    var factionStation = await GetFactionStationAsync(system).ConfigureAwait(false);
                    if (factionStation != null)
                    {
                        record.system = system;
                        record.station = factionStation;
                        return;
                    }
                }

                // Settle for highest influence faction presence, with no station found
                record.system = factionSystems.FirstOrDefault();
                record.station = null;
            }
        }

        private static async Task<string> GetFactionStationAsync(string factionSystem)
        {
            if (factionSystem == null) { return null; }
            var factionStarSystem = await EDDI.Instance.DataProvider.GetOrFetchStarSystemAsync(factionSystem, true, false).ConfigureAwait(false);

            if (factionStarSystem != null)
            {
                // Filter stations within the faction system which meet the station type prioritization,
                // max distance from the main star, game version, and landing pad size requirements
                var padSize = EDDI.Instance.GameState.CurrentShip?.Size ?? LandingPadSize.Large;
                var factionStations = !ConfigService.Instance.navigationMonitorConfiguration.prioritizeOrbitalStations && EDDI.Instance.GameState.inHorizons
                    ? factionStarSystem.stations.ToList()
                    : factionStarSystem.orbitalstations;
                factionStations = factionStations
                    .Where(s => s.Model != StationModel.FleetCarrier)
                    .Where(s => s.stationservices.Count > 0)
                    .Where(s => s.distancefromstar <= ConfigService.Instance.navigationMonitorConfiguration.maxSearchDistanceFromStarLs)
                    .Where(s => s.landingPads.LandingPadCheck(padSize))
                    .ToList();

                // Build list to find the faction station nearest to the main star
                var nearestList = new SortedList<decimal, string>();
                foreach (var station in factionStations)
                {
                    if (!nearestList.ContainsKey(station.distancefromstar ?? 0))
                    {
                        nearestList.Add(station.distancefromstar ?? 0, station.name);
                    }
                }

                // Faction station nearest to the main star
                return nearestList.Values.FirstOrDefault();
            }
            return null;
        }

        private static string FindHomeSystem(string faction, List<string> factionSystems)
        {
            // Look for system which is part of faction name
            foreach (var system in factionSystems)
            {
                var pattern = @"\b" + Regex.Escape(system) + @"\b";
                if (Regex.IsMatch(faction, pattern)) { return system; }
            }
            return null;
        }

        static void RaiseOnUIThread(EventHandler handler, object sender)
        {
            if (handler != null)
            {
                var uiSyncContext = SynchronizationContext.Current ?? new SynchronizationContext();
                if (uiSyncContext == null)
                {
                    handler(sender, EventArgs.Empty);
                }
                else
                {
                    uiSyncContext.Send(delegate { handler(sender, EventArgs.Empty); }, null);
                }
            }
        }
    }
}
