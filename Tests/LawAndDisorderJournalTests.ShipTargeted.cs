using EddiEvents;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace Tests
{
    public partial class LawAndDisorderJournalTests
    {
        [TestMethod]
        public void CapturedTargetStagesPreserveMissingVersusZeroAndGlobalBounty()
        {
            var stage2 = Parse<ShipTargetedEvent>("""
                {"timestamp":"2026-12-09T05:59:46Z","event":"ShipTargeted","TargetLocked":true,"Ship":"independant_trader","ScanStage":2,"ShieldHealth":0.0,"HullHealth":100.0,"Faction":"Pilots' Federation Local Branch","LegalStatus":"Unknown","LocalUnconfirmedFactionFine":0,"LocalUnconfirmedFactionBounty":0}
                """);
            Assert.AreEqual(0M, stage2.localfactionfine);
            Assert.AreEqual(0M, stage2.localfactionbounty);
            Assert.IsNull(stage2.globalfine);
            Assert.IsNull(stage2.globalbounty);
            Assert.AreEqual(0M, stage2.bounty);
            Assert.IsNull(stage2.localpowerfine);
            Assert.IsNull(stage2.localpowerbounty);
            Assert.AreEqual("Pilots' Federation Local Branch", stage2.faction);
            Assert.AreEqual("Unknown", stage2.LegalStatus.edname);

            var stage3 = Parse<ShipTargetedEvent>("""
                {"timestamp":"2026-12-09T06:36:28Z","event":"ShipTargeted","TargetLocked":true,"Ship":"ferdelance","ScanStage":3,"PilotName":"$npc_name_decorate:#name=Ginger Liz;","PilotName_Localised":"Ginger Liz","PilotRank":"Expert","ShieldHealth":100.0,"HullHealth":100.0,"Faction":"Crom Silver Boys","LegalStatus":"Hunter","GlobalFine":0,"GlobalBounty":692900,"LocalUnconfirmedFactionFine":0,"LocalUnconfirmedFactionBounty":0,"LocalUnconfirmedPowerFine":0,"LocalUnconfirmedPowerBounty":0}
                """);
            Assert.AreEqual(692900M, stage3.globalbounty);
            Assert.AreEqual(0M, stage3.globalfine);
            Assert.AreEqual(0M, stage3.localpowerfine);
            Assert.AreEqual(0M, stage3.localpowerbounty);
            Assert.AreEqual(692900M, stage3.bounty);
            Assert.AreEqual("Hunter", stage3.LegalStatus.edname);
        }

        [TestMethod]
        public void SyntheticTargetAmountsKeepPrecisionAndSumReportedBounties()
        {
            var target = Parse<ShipTargetedEvent>("""
                {"timestamp":"2026-12-09T06:36:28Z","event":"ShipTargeted","TargetLocked":true,"Ship":"sidewinder","ScanStage":3,"GlobalFine":3000000000.25,"GlobalBounty":4000000000,"LocalUnconfirmedFactionFine":1.25,"LocalUnconfirmedFactionBounty":2,"LocalUnconfirmedPowerFine":3,"LocalUnconfirmedPowerBounty":4}
                """);
            Assert.AreEqual(4000000006M, target.bounty);
            Assert.AreEqual(3000000000.25M, target.globalfine);
            Assert.AreEqual(4000000000M, target.globalbounty);
            Assert.AreEqual(1.25M, target.localfactionfine);
            Assert.AreEqual(2M, target.localfactionbounty);
            Assert.AreEqual(3M, target.localpowerfine);
            Assert.AreEqual(4M, target.localpowerbounty);
            var unlocked = Parse<ShipTargetedEvent>("""
                {"timestamp":"2026-12-09T06:42:10Z","event":"ShipTargeted","TargetLocked":false}
                """);
            Assert.IsNull(unlocked.bounty);
            Assert.IsNull(unlocked.globalbounty);
            Assert.IsNull(unlocked.localpowerbounty);
        }
    }
}
