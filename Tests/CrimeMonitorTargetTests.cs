using EddiCore;
using EddiCrimeMonitor;
using EddiDataDefinitions;
using EddiEvents;
using EddiJournalMonitor;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Tests
{
    [TestClass, TestCategory("UnitTests"), DoNotParallelize]
    public class CrimeMonitorTargetTests : TestBase
    {
        private CrimeMonitor monitor;

        [TestInitialize]
        public async Task Initialize()
        {
            MakeSafe();
            EDDI.Instance.DataProvider = CreateIsolatedTestDataProvider(out var spansh, out _);
            spansh.Expect("dump/5581611930322", Encoding.UTF8.GetString(Properties.Resources.SpanshStarSystemDumpCalenerro));
            await EDDI.Instance.DataProvider.GetOrFetchStarSystemAsync(5581611930322);
            monitor = new CrimeMonitor();
        }

        private Task Update(string fields)
        {
            var line = "{\"timestamp\":\"2026-12-13T06:00:00Z\",\"event\":\"ShipTargeted\"," + fields + "}";
            var targetEvent = (ShipTargetedEvent)JournalMonitor.ParseJournalEntry(line).Single();
            return monitor.postHandleShipTargetedEventAsync(targetEvent);
        }

        [TestMethod]
        public async Task PartialScanLegalStatusCanBeRefreshedAfterStageThree()
        {
            await Update("""
                "TargetLocked":true,"Ship":"anaconda","ScanStage":2,"PilotName":"Example pilot","Faction":"Calennero Crew","LegalStatus":"Unknown"
                """);
            var target = monitor.shipTargets.Single();
            Assert.AreEqual("Calennero Crew", target.faction);
            Assert.AreEqual(Superpower.Independent, target.Allegiance);
            Assert.AreEqual(LegalStatus.Unknown, target.LegalStatus);

            await Update("""
                "TargetLocked":true,"Ship":"anaconda","ScanStage":3,"PilotName":"Example pilot","LegalStatus":"Unknown","GlobalBounty":662100
                """);
            await Update("""
                "TargetLocked":true,"Ship":"anaconda","ScanStage":3,"PilotName":"Example pilot","PilotRank":"Deadly","LegalStatus":"Warrant","GlobalBounty":0
                """);
            Assert.AreSame(target, monitor.shipTargets.Single());
            Assert.AreEqual(LegalStatus.Warrant, target.LegalStatus);
            Assert.AreEqual(CombatRating.Deadly, target.CombatRank);
            Assert.AreEqual(0M, target.globalbounty);
            Assert.AreEqual(0M, target.bounty);
            Assert.AreEqual("Calennero Crew", target.faction);
        }

        [TestMethod]
        public async Task MissingAmountsPreserveCachedValuesAndExplicitZerosClearThem()
        {
            await Update("""
                "TargetLocked":true,"Ship":"anaconda","ScanStage":3,"PilotName":"Example pilot","Power":"Aisling Duval","LegalStatus":"Hunter","GlobalFine":6000,"GlobalBounty":662100,"LocalUnconfirmedFactionFine":5400,"LocalUnconfirmedFactionBounty":2400,"LocalUnconfirmedPowerFine":600,"LocalUnconfirmedPowerBounty":600
                """);
            await Update("""
                "TargetLocked":true,"Ship":"anaconda","ScanStage":2,"PilotName":"Example pilot","LocalUnconfirmedFactionBounty":1200
                """);
            var target = monitor.shipTargets.Single();
            Assert.AreEqual(663900M, target.bounty);
            Assert.AreEqual(6000M, target.globalfine);
            Assert.AreEqual(662100M, target.globalbounty);
            Assert.AreEqual(5400M, target.localfactionfine);
            Assert.AreEqual(1200M, target.localfactionbounty);
            Assert.AreEqual(600M, target.localpowerfine);
            Assert.AreEqual(600M, target.localpowerbounty);
            Assert.AreEqual(Power.AislingDuval, target.Power);
            Assert.AreEqual(LegalStatus.Hunter, target.LegalStatus);

            await Update("""
                "TargetLocked":true,"Ship":"anaconda","ScanStage":3,"PilotName":"Example pilot","Power":"None","GlobalFine":0,"GlobalBounty":0,"LocalUnconfirmedFactionFine":0,"LocalUnconfirmedFactionBounty":0,"LocalUnconfirmedPowerFine":0,"LocalUnconfirmedPowerBounty":0
                """);
            Assert.AreEqual(0M, target.bounty);
            Assert.AreEqual(0M, target.globalfine);
            Assert.AreEqual(0M, target.globalbounty);
            Assert.AreEqual(0M, target.localfactionfine);
            Assert.AreEqual(0M, target.localfactionbounty);
            Assert.AreEqual(0M, target.localpowerfine);
            Assert.AreEqual(0M, target.localpowerbounty);
            Assert.AreEqual(Power.None, target.Power);
        }

        [TestMethod]
        public async Task FactionChangesRefreshAllegianceWithoutLosingOtherDetails()
        {
            await Update("""
                "TargetLocked":true,"Ship":"anaconda","ScanStage":3,"PilotName":"Example pilot","Faction":"Calennero Crew","LegalStatus":"Unknown","GlobalBounty":123
                """);
            await Update("""
                "TargetLocked":true,"Ship":"anaconda","ScanStage":2,"PilotName":"Example pilot","Faction":"Calennero State Industries"
                """);
            var target = monitor.shipTargets.Single();
            Assert.AreEqual("Calennero State Industries", target.faction);
            Assert.AreEqual(Superpower.Empire, target.Allegiance);
            Assert.AreEqual(123M, target.globalbounty);
            Assert.AreEqual(LegalStatus.Unknown, target.LegalStatus);
        }

        [TestMethod]
        [DataRow(false)]
        [DataRow(true)]
        public async Task FailedFactionLookupRetriesOnLaterScan(bool pledged)
        {
            // An empty fake provider makes the first lookup fail without making network requests.
            EDDI.Instance.DataProvider = CreateIsolatedTestDataProvider(out var spansh, out _);
            var powerField = pledged ? ",\"Power\":\"Aisling Duval\"" : "";
            await Update("""
                "TargetLocked":true,"Ship":"anaconda","ScanStage":2,"PilotName":"Example pilot","Faction":"Calennero Crew","LegalStatus":"Unknown"
                """ + powerField);
            var target = monitor.shipTargets.Single();
            Assert.AreEqual("Calennero Crew", target.faction);
            Assert.AreEqual(pledged ? Superpower.Empire : null, target.Allegiance);

            // Populate the same provider's faction cache before the next scan.
            spansh.Expect("dump/5581611930322", Encoding.UTF8.GetString(Properties.Resources.SpanshStarSystemDumpCalenerro));
            await EDDI.Instance.DataProvider.GetOrFetchStarSystemAsync(5581611930322);
            await Update("""
                "TargetLocked":true,"Ship":"anaconda","ScanStage":3,"PilotName":"Example pilot","Faction":"Calennero Crew","LegalStatus":"Warrant"
                """);
            Assert.AreSame(target, monitor.shipTargets.Single());
            Assert.AreEqual(LegalStatus.Warrant, target.LegalStatus);
            Assert.AreEqual(pledged ? Power.AislingDuval : null, target.Power);

            // Inspect faction allegiance independently of the power's preferred allegiance.
            target.Power = null;
            Assert.AreEqual(Superpower.Independent, target.Allegiance);
        }

        [TestMethod]
        public async Task UnnamedContactsAndUnlockDoNotPolluteNamedTargets()
        {
            await Update("""
                "TargetLocked":true,"Ship":"krait_light","ScanStage":2,"LegalStatus":"Hunter","GlobalBounty":100
                """);
            await Update("""
                "TargetLocked":true,"Ship":"type9","ScanStage":2,"LegalStatus":"Unknown"
                """);
            Assert.IsEmpty(monitor.shipTargets);
            await Update("""
                "TargetLocked":true,"Ship":"anaconda","ScanStage":3,"PilotName":"Example pilot","GlobalBounty":123
                """);
            await Update("""
                "TargetLocked":false
                """);
            Assert.AreEqual(123M, monitor.shipTargets.Single().globalbounty);
        }

        [TestMethod]
        public async Task RetargetingDoesNotMergeDifferentNamedShipsOrSameNameDifferentModels()
        {
            await Update("""
                "TargetLocked":true,"Ship":"anaconda","ScanStage":3,"PilotName":"First","GlobalBounty":123
                """);
            await Update("""
                "TargetLocked":true,"Ship":"sidewinder","ScanStage":2,"PilotName":"Second","GlobalFine":50
                """);
            await Update("""
                "TargetLocked":true,"Ship":"sidewinder","ScanStage":3,"PilotName":"First","GlobalBounty":456
                """);
            await Update("""
                "TargetLocked":true,"Ship":"anaconda","ScanStage":3,"PilotName":"First","GlobalBounty":0
                """);
            Assert.HasCount(3, monitor.shipTargets);
            Assert.AreEqual(0M, monitor.shipTargets.Single(t => t.name == "First" && t.ship == "Anaconda").globalbounty);
            Assert.AreEqual(456M, monitor.shipTargets.Single(t => t.name == "First" && t.ship == "Sidewinder").globalbounty);
            var second = monitor.shipTargets.Single(t => t.name == "Second");
            Assert.AreEqual(50M, second.globalfine);
            Assert.IsNull(second.globalbounty);
        }
    }
}
