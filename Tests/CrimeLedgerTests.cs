using EddiEvents;
using EddiCrimeMonitor;
using EddiDataDefinitions;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using System;
using System.Linq;

namespace Tests
{
    [TestClass, TestCategory("UnitTests")]
    public class CrimeLedgerTests
    {
        private static Event Event(string name, string rest="")
        {
            var data = JObject.Parse("{\"timestamp\":\"2026-12-14T02:27:39Z\",\"event\":\""+name+"\""+rest+"}");
            if (name is "SupercruiseEntry" or "FSDJump")
            {
                var complete = JObject.Parse(name == "SupercruiseEntry" ? EnteredSupercruiseEvent.SAMPLE : JumpedEvent.SAMPLES[0]);
                complete.Merge(data);
                data = complete;
            }
            return CrimeLedgerTestEvents.Parse(data.ToString());
        }
        private static CrimeLedger Ledger() => new(new CrimeLedgerState());
        private static void Crime(CrimeLedger ledger,string entries) => ledger.Apply(Event("CommitCrime",",\"CrimeType\":\"assault\",\"Jurisdictions\":["+entries+"]"));
        private static string Entry(string fields="",string type="Faction",string name="Example") => "{\"Type\":\""+type+"\",\"Name\":\""+name+"\",\"Confirmed\":false,\"Hostile\":true"+fields+"}";

        [TestMethod]
        public void PendingAndConfirmedAmountsAndAuthorityTypesStayIndependent()
        {
            var ledger=Ledger();
            Crime(ledger,Entry(",\"Fine\":800,\"FactionID\":1")+","+Entry(",\"Bounty\":200,\"PowerID\":10","Power"));
            var confirmed=JObject.Parse(Entry(",\"Bounty\":100"));confirmed["Confirmed"]=true;
            Crime(ledger,confirmed.ToString());
            Assert.HasCount(2,ledger.State.records);
            var faction=ledger.State.records.Single(r=>r.type=="Faction");
            Assert.AreEqual(800L,faction.unconfirmedfine);Assert.AreEqual(100L,faction.confirmedbounty);
            Assert.AreEqual(0L,faction.confirmedfine);Assert.IsTrue(faction.hostile);
            Assert.AreEqual(200L,ledger.State.records.Single(r=>r.type=="Power").unconfirmedbounty);
        }

        [TestMethod]
        public void ConfirmationTransfersMatchedAmountsAndLeavesOmittedPowerAlone()
        {
            var ledger=Ledger();Crime(ledger,Entry(",\"Fine\":3200,\"Bounty\":4800")+","+Entry(",\"Fine\":800,\"Bounty\":1200","Power"));
            ledger.Apply(Event("CrimeConfirm",",\"Jurisdictions\":[{\"Type\":\"Faction\",\"Name\":\"Example\",\"ConfirmedFine\":3200,\"ConfirmedBounty\":4800}]"));
            var faction=ledger.State.records.Single(r=>r.type=="Faction");
            Assert.AreEqual(3200L,faction.confirmedfine);Assert.AreEqual(4800L,faction.confirmedbounty);
            Assert.AreEqual(0L,faction.unconfirmedfine);Assert.AreEqual(0L,faction.unconfirmedbounty);
            Assert.AreEqual(1200L,ledger.State.records.Single(r=>r.type=="Power").unconfirmedbounty);
            var next=JObject.Parse(Entry(",\"Bounty\":4800"));next["Confirmed"]=true;Crime(ledger,next.ToString());
            Assert.AreEqual(9600L,faction.confirmedbounty);Assert.AreEqual(3200L,faction.confirmedfine);
            var power=ledger.State.records.Single(r=>r.type=="Power");
            var powerOffence=JObject.Parse(Entry(",\"Bounty\":1200","Power"));powerOffence["Confirmed"]=true;Crime(ledger,powerOffence.ToString());
            Assert.AreEqual(1200L,power.confirmedbounty);Assert.AreEqual(1200L,power.unconfirmedbounty);Assert.IsTrue(power.needsreconciliation);
        }

        [TestMethod]
        [DataRow(false)]
        [DataRow(true)]
        public void EscapeReviewsOnlyPendingPowerAmountsLinkedToAnUnreportedConfirmation(bool explicitPowerConfirmation)
        {
            var ledger = Ledger();
            ledger.MarkReviewed();
            Crime(ledger, Entry(",\"Fine\":800,\"FactionID\":1") + "," +
                Entry(",\"Fine\":200,\"PowerID\":200120", "Power", "Torval"));
            // A distinct offence in the same second must not become a companion merely because its timestamp matches.
            Crime(ledger, Entry(",\"Fine\":1200,\"FactionID\":2", "Faction", "Other") + "," +
                Entry(",\"Fine\":300,\"PowerID\":200120", "Power", "Torval"));
            ledger.Apply(Event("CrimeConfirm", """
                ,"Jurisdictions":[{"Type":"Faction","Name":"Example","FactionID":1,"ConfirmedFine":800}]
                """));
            if (explicitPowerConfirmation)
            {
                ledger.Apply(Event("CrimeConfirm", """
                    ,"Jurisdictions":[{"Type":"Power","Name":"Torval","PowerID":200120,"ConfirmedFine":500}]
                    """));
            }

            // Pending links must survive normal monitor persistence before the instance transition.
            ledger = new CrimeLedger(JsonConvert.DeserializeObject<CrimeLedgerState>(JsonConvert.SerializeObject(ledger.State)));
            ledger.Apply(Event("SupercruiseEntry"));
            var power = ledger.State.records.Single(r => r.powerid == 200120);
            Assert.AreEqual(explicitPowerConfirmation ? 500L : 0L, power.confirmedfine);
            Assert.AreEqual(0L, power.unconfirmedfine);
            Assert.AreEqual(!explicitPowerConfirmation, power.needsreconciliation);
            Assert.DoesNotContain(r => r.factionid == 2, ledger.State.records);
            if (!explicitPowerConfirmation)
            {
                var review = power.history.Single(h => h.note == power.reconciliationreason);
                Assert.AreEqual(200L, review.fine);
                Assert.Contains("CrimeConfirm", review.note);
                Assert.AreEqual(300L, power.history.Single(h => h.note == EddiCrimeMonitor.Properties.CrimeLedger_Untranslated.EscapeNote).fine);
            }
        }

        [TestMethod]
        public void UnmatchedConfirmationAndMissingComponentsDoNotInventBalances()
        {
            var ledger=Ledger();Crime(ledger,Entry(",\"Fine\":800,\"Bounty\":100"));
            ledger.Apply(Event("CrimeConfirm",",\"Jurisdictions\":[{\"Type\":\"Faction\",\"Name\":\"Example\",\"ConfirmedBounty\":200}]"));
            var record=ledger.State.records.Single();
            Assert.IsTrue(record.needsreconciliation);Assert.AreEqual(0L,record.confirmedbounty);
            Assert.AreEqual(100L,record.unconfirmedbounty);Assert.AreEqual(800L,record.unconfirmedfine);
            Assert.IsNull(record.history.Last().fine);Assert.AreEqual(200L,record.history.Last().bounty);
        }

        [TestMethod]
        [DataRow(false)]
        [DataRow(true)]
        public void EscapeDoesNotLabelDisputedFinesAsCleared(bool versionOneSave)
        {
            var ledger = Ledger();
            ledger.MarkReviewed();
            Crime(ledger, Entry(",\"Fine\":4800,\"Bounty\":49600") + "," +
                Entry(",\"Fine\":1200,\"Bounty\":12400", "Power", "Torval"));
            var noFireZoneFine = Entry(",\"Fine\":800") + "," + Entry(",\"Fine\":200", "Power", "Torval");
            Crime(ledger, noFireZoneFine);
            Crime(ledger, noFireZoneFine);
            ledger.Apply(Event("CrimeConfirm", """
                ,"Jurisdictions":[{"Type":"Power","Name":"Torval","ConfirmedFine":1400,"ConfirmedBounty":12400}]
                """));
            ledger.Apply(Event("CrimeConfirm", """
                ,"Jurisdictions":[{"Type":"Faction","Name":"Example","ConfirmedFine":5600,"ConfirmedBounty":49600}]
                """));

            var faction = ledger.State.records.Single(r => r.type == "Faction");
            var power = ledger.State.records.Single(r => r.type == "Power");
            Assert.AreEqual(6400L, faction.unconfirmedfine);
            Assert.AreEqual(1600L, power.unconfirmedfine);

            var saved = JObject.FromObject(ledger.State);
            if (versionOneSave)
            {
                saved["version"] = 1;
                foreach (var entry in saved["records"].SelectMany(record => record["history"]).Cast<JObject>())
                {
                    entry.Remove("unmatchedconfirmations");
                    if (entry["note"]?.Type == JTokenType.String) { entry["note"] = "Saved note from another locale."; }
                }
            }

            ledger = new CrimeLedger(saved.ToObject<CrimeLedgerState>());
            Assert.AreEqual(CrimeLedgerState.CurrentVersion, ledger.State.version);
            Assert.IsTrue(ledger.State.records.All(r =>
                r.history.Last().unmatchedconfirmations == PendingCrimeAmount.Fine));
            ledger.Apply(Event("SupercruiseEntry"));
            faction = ledger.State.records.Single(r => r.type == "Faction");
            power = ledger.State.records.Single(r => r.type == "Power");
            Assert.AreEqual(49600L, faction.confirmedbounty);
            Assert.AreEqual(12400L, power.confirmedbounty);
            foreach (var record in new[] { faction, power })
            {
                Assert.IsTrue(record.needsreconciliation);
                Assert.AreEqual(0L, record.confirmedfine);
                Assert.AreEqual(0L, record.unconfirmedfine);
                Assert.DoesNotContain(h => h.note == EddiCrimeMonitor.Properties.CrimeLedger_Untranslated.EscapeNote, record.history);
            }
        }

        [TestMethod]
        [DataRow(EnteredSupercruiseEvent.NAME)]
        [DataRow(JumpedEvent.NAME)]
        [DataRow(CrimeLedgerHistorySource.ManualCorrection)]
        [DataRow(CrimeConfirmedEvent.NAME)]
        public void OlderSaveDoesNotReopenAConfirmationFromAnEarlierPendingBalance(string resetSource)
        {
            var record = new CrimeRecord
            {
                type = CrimeJurisdictionType.Faction,
                name = "Example",
                unconfirmedfine = 200,
                needsreconciliation = true,
                history =
                [
                    new() { source = CrimeReportedEvent.NAME, fine = 800, confirmed = false },
                    new() { source = CrimeConfirmedEvent.NAME, fine = 600 },
                    new() { source = resetSource, fine = 800, correctedunconfirmedfine = 0 },
                    new() { source = CrimeReportedEvent.NAME, fine = 200, confirmed = false }
                ]
            };
            var saved = JsonConvert.SerializeObject(new CrimeLedgerState { version = 1, records = [record] });
            var ledger = new CrimeLedger(JsonConvert.DeserializeObject<CrimeLedgerState>(saved));
            var restored = ledger.State.records.Single();

            ledger.Apply(Event("SupercruiseEntry"));

            var escape = restored.history.Single(h => h.note == EddiCrimeMonitor.Properties.CrimeLedger_Untranslated.EscapeNote);
            Assert.AreEqual(200L, escape.fine);
            Assert.AreEqual(0L, restored.unconfirmedfine);
        }

        [TestMethod]
        public void EscapeClearsUndisputedBountyAlongsideADisputedFine()
        {
            var ledger = Ledger();
            Crime(ledger, Entry(",\"Fine\":800,\"Bounty\":200"));
            ledger.Apply(Event("CrimeConfirm", """
                ,"Jurisdictions":[{"Type":"Faction","Name":"Example","ConfirmedFine":600}]
                """));
            var record = ledger.State.records.Single();
            Assert.AreEqual(800L, record.unconfirmedfine);
            Assert.AreEqual(200L, record.unconfirmedbounty);

            ledger.Apply(Event("SupercruiseEntry"));

            var escape = record.history.Single(h => h.note == EddiCrimeMonitor.Properties.CrimeLedger_Untranslated.EscapeNote);
            Assert.AreEqual(0L, escape.fine);
            Assert.AreEqual(200L, escape.bounty);
            Assert.AreEqual(0L, record.unconfirmedbounty);
            Assert.AreEqual(0L, record.confirmedfine);
            Assert.IsTrue(record.needsreconciliation);
            Assert.AreEqual(600L, record.history.Single(h => h.source == CrimeConfirmedEvent.NAME).fine);
        }

        [TestMethod]
        [DataRow("StartJump")]
        [DataRow("LeaveBody")]
        [DataRow("LoadGame")]
        [DataRow("Location")]
        public void OtherTransitionsDoNotClearPendingLiabilities(string transition)
        {
            var ledger=Ledger();Crime(ledger,Entry(",\"Bounty\":100"));
            var unchanged = transition switch
            {
                "LeaveBody" => new NearSurfaceEvent(DateTime.UtcNow, false, "Example", 1, "Body", 1),
                "Location" => CrimeLedgerTestEvents.Parse(LocationEvent.SAMPLE),
                "StartJump" => CrimeLedgerTestEvents.Parse(FSDEngagedEvent.SAMPLES[0]),
                "LoadGame" => CrimeLedgerTestEvents.Parse(CommanderContinuedEvent.SAMPLE),
                _ => throw new InvalidOperationException()
            };
            ledger.Apply(unchanged);
            Assert.AreEqual(100L,ledger.State.records.Single().unconfirmedbounty);
        }

        [TestMethod]
        [DataRow("SupercruiseEntry", false, false)]
        [DataRow("SupercruiseEntry", true, false)]
        [DataRow("SupercruiseEntry", false, true)]
        [DataRow("FSDJump", false, false)]
        [DataRow("FSDJump", true, false)]
        [DataRow("FSDJump", false, true)]
        public void CompletedTravelClearsOnlyPendingLiabilitiesRegardlessOfOwnership(string transition, bool taxi, bool multicrew)
        {
            var ledger = Ledger();
            Crime(ledger, Entry(",\"Fine\":800,\"Bounty\":100") + "," + Entry(",\"Fine\":200", "Power"));
            var record = ledger.State.records.First();
            record.confirmedbounty = 548000;
            var travel = Event(transition, ",\"Taxi\":" + taxi.ToString().ToLowerInvariant() + ",\"Multicrew\":" + multicrew.ToString().ToLowerInvariant());
            travel.raw = "This is deliberately not JSON.";
            Assert.IsTrue(ledger.Apply(travel));
            Assert.AreEqual(548000L, record.confirmedbounty);
            Assert.AreEqual(0L, ledger.State.records.Sum(r => r.unconfirmedfine + r.unconfirmedbounty));
            Assert.AreEqual(travel.type, record.history.Last().source);
        }

        [TestMethod]
        public void PayoffUsesFaceValueAndDoesNotClearOmittedAuthorities()
        {
            var ledger=Ledger();var faction=ledger.Find("Faction", "Example");ledger.Correct(faction,800,548000,0,0);
            var other=ledger.Find("Power", "Power", power: 10);ledger.Correct(other,200,0,0,0);
            ledger.Apply(Event("CrimeBountyPayoff",",\"WasGlobalPayoff\":1,\"MaxTierPaidOff\":3,\"Jurisdictions\":[{\"Type\":\"Faction\",\"Name\":\"Example\",\"CrimeTier\":3,\"Fine\":800,\"Bounty\":548000},{\"Type\":\"PilotsFederation\",\"Name\":\"$faction_PilotsFederation;\",\"Name_Localised\":\"Pilots' Federation\",\"CrimeTier\":0,\"Fine\":0,\"Bounty\":0}]"));
            Assert.AreEqual(0L,faction.confirmedbounty);Assert.AreEqual(0L,faction.confirmedfine);Assert.AreEqual(200L,other.confirmedfine);
            var receipt=faction.history.Last();Assert.AreEqual(548000L,receipt.bounty);
            Assert.AreEqual(3,receipt.maxtierpaidoff);Assert.AreEqual(3,faction.lastreportedtier);
            Assert.DoesNotContain(r => r.type == "PilotsFederation", ledger.State.records,
                "Explicit zero payoffs do not leave resolved rows or histories.");
            Assert.DoesNotContain(faction, ledger.State.records);
            Assert.AreSame(other, ledger.State.records.Single());
        }

        [TestMethod]
        public void ResolvedRowsArePrunedOnLoadButUnresolvedZeroBalancesRemain()
        {
            var state = new CrimeLedgerState { records = new()
            {
                new() { type="Faction", name="Resolved", history=new() { new() { fine=800 } } },
                new() { type="Faction", name="Review", needsreconciliation=true, history=new() { new() { fine=100 } } },
                new() { type="Faction", name="Pending", unconfirmedfine=10 },
                new() { type="Power", name="Confirmed", confirmedbounty=200 }
            } };
            var ledger = new CrimeLedger(state);
            Assert.HasCount(3, ledger.State.records);
            Assert.DoesNotContain(r => r.name == "Resolved", ledger.State.records);
            Assert.HasCount(1, ledger.State.records.Single(r => r.name == "Review").history);
        }

        [TestMethod]
        public void EscapeRemovesResolvedRowsButPreservesRowsWithReviewIssues()
        {
            var ledger = Ledger();
            Crime(ledger, Entry(",\"Fine\":100"));
            var clear = ledger.State.records.Single();
            var review = ledger.Find("Power", "Review");
            ledger.Correct(review, 0, 0, 10, 0);
            ledger.RequestReview(review);
            ledger.Apply(Event("SupercruiseEntry"));
            Assert.DoesNotContain(clear, ledger.State.records);
            Assert.AreSame(review, ledger.State.records.Single());
            Assert.IsTrue(review.needsreconciliation);
            Assert.AreEqual(0L, review.unconfirmedfine);
            ledger.Correct(review, 0, 0, 0, 0);
            Assert.IsEmpty(ledger.State.records);
        }

        [TestMethod]
        public void IndividualFinePayoffPreservesOtherComponentsAndCapsUnderflow()
        {
            var ledger=Ledger();var r=ledger.Find("Faction", "Example");ledger.Correct(r,200,400,10,20);
            ledger.Apply(Event("CrimeBountyPayoff",",\"WasGlobalPayoff\":0,\"Jurisdictions\":[{\"Type\":\"Faction\",\"Name\":\"Example\",\"Fine\":1832}]"));
            Assert.AreEqual(0L,r.confirmedfine);Assert.AreEqual(400L,r.confirmedbounty);Assert.AreEqual(10L,r.unconfirmedfine);
            Assert.IsTrue(r.needsreconciliation);Assert.IsNull(r.history.Last().maxtierpaidoff);
        }

        [TestMethod]
        public void IdentityAttachesUnsignedIdOnlyToUnambiguousSameTypeName()
        {
            var ledger=Ledger();Crime(ledger,Entry(",\"Fine\":1"));
            Crime(ledger,Entry(",\"FactionID\":18446744073709551614,\"Fine\":2"));
            Assert.HasCount(1,ledger.State.records);Assert.AreEqual(3L,ledger.State.records.Single().unconfirmedfine);
            Assert.AreEqual(18446744073709551614UL,ledger.State.records.Single().factionid);
            Crime(ledger,Entry(",\"FactionID\":2,\"Fine\":3"));Assert.HasCount(2,ledger.State.records);
        }

        [TestMethod]
        public void ManualCorrectionsPreserveOffenceHistoryAndNullableSourceValues()
        {
            var ledger=Ledger();Crime(ledger,Entry(",\"Bounty\":100"));var r=ledger.State.records.Single();
            ledger.Correct(r,800,400,20,30);Assert.HasCount(2,r.history);Assert.IsNull(r.history[0].fine);
            Assert.AreEqual(100L,r.history[0].bounty);Assert.AreEqual("Manual correction",r.history[1].source);
            Assert.AreEqual(800L,r.confirmedfine);Assert.AreEqual(400L,r.confirmedbounty);
            Assert.AreEqual(20L,r.unconfirmedfine);Assert.AreEqual(30L,r.unconfirmedbounty);
            Assert.AreEqual(800L,r.history[1].fine);Assert.AreEqual(400L,r.history[1].bounty);
            Assert.AreEqual(20L,r.history[1].correctedunconfirmedfine);Assert.AreEqual(30L,r.history[1].correctedunconfirmedbounty);
            Assert.ThrowsExactly<ArgumentOutOfRangeException>(()=>ledger.Correct(r,-1,0,0,0));
        }

        [TestMethod]
        public void MigrationPreservesClaimsAndArchivesSuperpowersWithoutCreatingDebt()
        {
            var ledger=Ledger();var faction=new FactionRecord("Example") { fines=800,baseclaims=120 };
            var empire=new FactionRecord("Empire") { bounties=12000 };
            ledger.Migrate(new[] { faction,empire });ledger.Migrate(new[] { faction,empire });
            Assert.HasCount(1,ledger.State.importedbalances);Assert.HasCount(1,ledger.State.archivedaggregates);
            Assert.HasCount(2,ledger.State.migrationoriginals);Assert.IsEmpty(ledger.State.records);
            Assert.AreEqual(120L,faction.baseclaims);Assert.AreEqual(800L,ledger.State.importedbalances[0].fines);
        }

        [TestMethod]
        [DataRow("Died","")]
        [DataRow("Resurrect",",\"Option\":\"rebuy\",\"Cost\":0")]
        [DataRow("Resurrect",",\"Option\":\"handin\",\"Cost\":500")]
        public void DeathAndSurrenderNeverReuseLegacyAutomaticClearing(string name,string rest)
        {
            var ledger=Ledger();Crime(ledger,Entry(",\"Fine\":10"));var r=ledger.State.records.Single();r.confirmedbounty=548000;
            ledger.MarkReviewed();
            var historyCount = r.history.Count;
            Assert.IsFalse(ledger.Apply(Event(name,rest)));
            Assert.AreEqual(548000L,r.confirmedbounty);Assert.AreEqual(10L,r.unconfirmedfine);
            Assert.IsFalse(r.needsreconciliation);Assert.IsTrue(ledger.State.historyincomplete);
            var expectedReason = Event(name, rest) is RespawnedEvent outcome
                ? string.Format(System.Globalization.CultureInfo.CurrentCulture,
                    EddiCrimeMonitor.Properties.CrimeLedger_Untranslated.RespawnNeedsReview, outcome.trigger, outcome.price)
                : EddiCrimeMonitor.Properties.CrimeLedger_Untranslated.DeathNeedsReview;
            Assert.AreEqual(expectedReason, ledger.State.reconciliationreason);
            Assert.HasCount(historyCount, r.history);
            var revision = ledger.Revision;
            Assert.IsFalse(ledger.Apply(Event(name,rest)));
            Assert.IsGreaterThan( revision, ledger.Revision, "Every live unsupported outcome must invalidate open edits.");
            Assert.IsFalse(r.needsreconciliation);
            Assert.HasCount(historyCount, r.history);
        }

        [TestMethod]
        public void PersistenceStoresPowerIdentityWithoutSerializingSharedResourceObjects()
        {
            var ledger=Ledger();
            var record=ledger.Find("Power", "Zemina Torval", power: 200120);
            ledger.Correct(record, 100, 0, 0, 0);
            Assert.IsNotNull(record.Power);
            var json=JsonConvert.SerializeObject(ledger.State);
            Assert.DoesNotContain( "\"Power\":", json );Assert.DoesNotContain( "\"DisplayName\":", json );
            var restored=new CrimeLedger(JsonConvert.DeserializeObject<CrimeLedgerState>(json));
            Assert.AreEqual(200120L,restored.State.records.Single().powerid);Assert.AreSame(Power.ZeminaTorval,restored.State.records.Single().Power);
        }

        [TestMethod]
        public void UnsupportedFutureLedgerVersionIsNotSilentlyDowngraded()
        {
            var state=new CrimeLedgerState { version=CrimeLedgerState.CurrentVersion + 1 };
            Assert.ThrowsExactly<NotSupportedException>(()=>new CrimeLedger(state));Assert.AreEqual(CrimeLedgerState.CurrentVersion + 1,state.version);
        }

        [TestMethod]
        public void OverflowDoesNotPartiallyApplyAmountsOrHistory()
        {
            var ledger=Ledger();Crime(ledger,Entry(",\"Fine\":100"));
            var overflowing = new CrimeReportedEvent(DateTime.UtcNow, "assault", null,
                new() { new() { type="Faction", name="Example", fine=50 },
                        new() { type="Faction", name="Example", fine=long.MaxValue } });
            Assert.IsFalse(ledger.Apply(overflowing));
            Assert.HasCount(1,ledger.State.records);
            Assert.AreEqual(100L,ledger.State.records.Single().unconfirmedfine);
            Assert.HasCount(1,ledger.State.records.Single().history);
            Assert.IsTrue(ledger.State.historyincomplete);
            Crime(ledger,Entry(",\"Fine\":20"));
            Assert.AreEqual(120L,ledger.State.records.Single().unconfirmedfine);
        }
    }
}
