using EddiDataDefinitions;
using EddiEvents;
using EddiJournalMonitor;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Newtonsoft.Json.Linq;
using System;
using System.Collections.Generic;
using System.Linq;
using Utilities.MetaVariables;

namespace Tests
{
    [TestClass, TestCategory("UnitTests")]
    public partial class LawAndDisorderJournalTests : TestBase
    {
        [TestInitialize]
        public void Initialize() => MakeSafe();

        private const string crimeReportedSample = "{\"timestamp\":\"2026-12-09T06:41:23Z\",\"event\":\"CommitCrime\",\"CrimeType\":\"dockingMinorBlockingLandingPad\",\"Jurisdictions\":[{\"Type\":\"Faction\",\"Name\":\"Crom Silver Boys\",\"FactionID\":633675453138,\"Fine\":800,\"Confirmed\":true,\"Hostile\":false},{\"Type\":\"Power\",\"Name\":\"Zemina Torval\",\"PowerID\":200120,\"Fine\":200,\"Confirmed\":true,\"Hostile\":false}]}";

        private const string crimeConfirmedSample = "{\"timestamp\":\"2026-12-10T06:35:35Z\",\"event\":\"CrimeConfirm\",\"Jurisdictions\":[{\"Type\":\"Faction\",\"Name\":\"The Fuel Rats Mischief\",\"FactionID\":180149016816751322,\"ConfirmedBounty\":4800,\"ConfirmedFine\":3200}]}";

        private const string crimePayoffSample = "{\"timestamp\":\"2026-12-10T06:54:52Z\",\"event\":\"CrimeBountyPayoff\",\"WasGlobalPayoff\":1,\"MaxTierPaidOff\":2,\"Jurisdictions\":[{\"Type\":\"Faction\",\"Name\":\"The Fuel Rats Mischief\",\"FactionID\":180149016816751322,\"CrimeTier\":2,\"Bounty\":316800,\"Fine\":3200},{\"Type\":\"Power\",\"Name\":\"Aisling Duval\",\"PowerID\":200020,\"CrimeTier\":2,\"Bounty\":79200,\"Fine\":800}]}";

        private static T Parse<T>(string line, bool fromLoad = false) where T : Event
        {
            var events = JournalMonitor.ParseJournalEntry(line, fromLoad);
            Assert.HasCount(1, events);
            Assert.IsInstanceOfType<T>(events[0]);
            Assert.AreEqual(line, events[0].raw);
            Assert.AreEqual(fromLoad, events[0].fromLoad);
            return (T)events[0];
        }

        [TestMethod]
        [DataRow(false)]
        [DataRow(true)]
        public void CapturedCrimePreservesBothJurisdictions(bool fromLoad)
        {
            var crime = Parse<CrimeReportedEvent>(crimeReportedSample, fromLoad);
            Assert.AreEqual(new DateTime(2026, 12, 9, 6, 41, 23, DateTimeKind.Utc), crime.timestamp);
            Assert.AreEqual("dockingMinorBlockingLandingPad", crime.crimetype);
            Assert.IsNull(crime.victim);
            Assert.HasCount(2, crime.jurisdictions);
            var faction = crime.jurisdictions[0];
            Assert.AreEqual("Faction", faction.type);
            Assert.AreEqual("Crom Silver Boys", faction.name);
            Assert.AreEqual(633675453138UL, faction.factionid);
            Assert.IsNull(faction.powerid);
            Assert.AreEqual(800L, faction.fine);
            Assert.IsNull(faction.bounty);
            Assert.IsTrue( faction.confirmed);
            Assert.IsFalse( faction.hostile);
            Assert.IsInstanceOfType<CrimeReportedJurisdiction>(faction);
            var power = crime.jurisdictions[1];
            Assert.AreEqual("Power", power.type);
            Assert.AreEqual("Zemina Torval", power.name);
            Assert.AreEqual(200120L, power.powerid);
            Assert.IsNull(power.factionid);
            Assert.AreEqual(200L, power.fine);
        }

        [TestMethod]
        public void SyntheticCrimePreservesUnconfirmedBountyAndUnknownJurisdiction()
        {
            var crime = Parse<CrimeReportedEvent>("""
                {"timestamp":"2026-12-09T06:41:23Z","event":"CommitCrime","CrimeType":"assault","Victim":"Example pilot","Jurisdictions":[{"Type":"FutureAuthority","Name":"Example authority","Bounty":0,"Confirmed":false,"Hostile":true}]}
                """);
            var entry = crime.jurisdictions.Single();
            Assert.AreEqual("Example pilot", crime.victim);
            Assert.AreEqual("FutureAuthority", entry.type);
            Assert.AreEqual(0L, entry.bounty);
            Assert.IsNull(entry.fine);
            Assert.IsNull(entry.factionid);
            Assert.IsNull(entry.powerid);
            Assert.IsFalse( entry.confirmed);
            Assert.IsTrue( entry.hostile);
        }

        [TestMethod]
        [DataRow(false, false)]
        [DataRow(false, true)]
        [DataRow(true, false)]
        [DataRow(true, true)]
        public void RequiredCrimeFlagsPreserveBothBooleanValues(bool confirmed, bool hostile)
        {
            var json = JObject.Parse(crimeReportedSample);
            foreach (var entry in (JArray)json["Jurisdictions"])
            {
                entry["Confirmed"] = confirmed;
                entry["Hostile"] = hostile;
            }
            var crime = Parse<CrimeReportedEvent>(json.ToString());
            foreach (var jurisdiction in crime.jurisdictions)
            {
                Assert.AreEqual(confirmed, jurisdiction.confirmed);
                Assert.AreEqual(hostile, jurisdiction.hostile);
                Assert.IsNull(jurisdiction.bounty); // Optional amounts remain absent, not zero.
            }
        }

        [TestMethod]
        [DataRow("Confirmed", "missing")]
        [DataRow("Hostile", "missing")]
        [DataRow("Confirmed", "null")]
        [DataRow("Hostile", "null")]
        [DataRow("Confirmed", "string")]
        [DataRow("Hostile", "string")]
        [DataRow("Confirmed", "number")]
        [DataRow("Hostile", "number")]
        public void RequiredCrimeFlagsDoNotDefaultMissingOrInvalidValuesToFalse(string field, string invalidValue)
        {
            var entry = new Dictionary<string, object>
            {
                ["Type"] = "Faction", ["Name"] = "Example faction",
                ["Confirmed"] = true, ["Hostile"] = true
            };
            switch (invalidValue)
            {
                case "missing": entry.Remove(field); break;
                case "null": entry[field] = null; break;
                case "string": entry[field] = "false"; break;
                case "number": entry[field] = 0L; break;
            }
            var data = new Dictionary<string, object> { ["Jurisdictions"] = new List<object> { entry } };
            if (invalidValue is "missing" or "null")
            {
                Assert.ThrowsExactly<ArgumentNullException>(() => EventParsing.ReportedCrimeJurisdictions(data));
            }
            else
            {
                Assert.ThrowsExactly<InvalidCastException>(() => EventParsing.ReportedCrimeJurisdictions(data));
            }
        }

        [TestMethod]
        [DataRow("{\"timestamp\":\"2016-06-10T14:32:03Z\",\"event\":\"CommitCrime\",\"CrimeType\":\"fireInNoFireZone\",\"Faction\":\"The Pilots Federation\",\"Victim\":\"Potapinski\",\"Fine\":210}")]
        [DataRow("{\"timestamp\":\"2016-06-10T14:32:03Z\",\"event\":\"CommitCrime\",\"CrimeType\":\"assault\",\"Faction\":\"The Pilots Federation\",\"Victim\":\"Potapinski\",\"Bounty\":210}")]
        public void RemovedLegacyAmountsDoNotGenerateFineOrBountyEvents(string line)
        {
            var crime = Parse<CrimeReportedEvent>(line);
            Assert.AreEqual("Crime reported", crime.type);
            Assert.IsEmpty(crime.jurisdictions);
            Assert.AreEqual("Potapinski", crime.victim);
        }

        [TestMethod]
        public void OnlyCurrentCrimeEventsAreRegistered()
        {
            Assert.AreEqual(typeof(CrimeReportedEvent), Events.TypeByName("Crime reported"));
            Assert.IsNull( Events.TypeByName("Crime recorded"));
            CollectionAssert.Contains(CrimeReportedEvent.SAMPLES, Events.SampleByName("Crime reported"));
            Assert.AreEqual(typeof(CrimeConfirmedEvent), Events.TypeByName("Crime confirmed"));
            CollectionAssert.Contains(CrimeConfirmedEvent.SAMPLES, Events.SampleByName("Crime confirmed"));
            Assert.AreEqual(typeof(CrimePayoffEvent), Events.TypeByName("Crime payoff"));
            CollectionAssert.Contains(CrimePayoffEvent.SAMPLES, Events.SampleByName("Crime payoff"));
            Assert.IsNull(Events.TypeByName("Bounty incurred"));
            Assert.IsNull(Events.TypeByName("Bounty paid"));
            Assert.IsNull(Events.TypeByName("Fine incurred"));
            Assert.IsNull(Events.TypeByName("Fine paid"));
        }

        [TestMethod]
        [DataRow(false)]
        [DataRow(true)]
        public void CapturedConfirmationPreservesOnlyReportedJurisdictions(bool fromLoad)
        {
            var confirmation = Parse<CrimeConfirmedEvent>(crimeConfirmedSample, fromLoad);
            Assert.AreEqual(new DateTime(2026, 12, 10, 6, 35, 35, DateTimeKind.Utc), confirmation.timestamp);
            var faction = confirmation.jurisdictions.Single();
            Assert.AreEqual("Faction", faction.type);
            Assert.AreEqual("The Fuel Rats Mischief", faction.name);
            Assert.AreEqual(180149016816751322UL, faction.factionid);
            Assert.IsNull(faction.powerid);
            Assert.AreEqual(4800L, faction.confirmedbounty);
            Assert.AreEqual(3200L, faction.confirmedfine);
            Assert.IsInstanceOfType<CrimeConfirmedJurisdiction>(faction);
        }

        [TestMethod]
        public void ConfirmationDoesNotInferPowerEntriesFromPriorOffences()
        {
            var offence = Parse<CrimeReportedEvent>("""
                {"timestamp":"2026-12-10T06:35:14Z","event":"CommitCrime","CrimeType":"onFoot_assault","Victim":"Samuel Mayer","Jurisdictions":[{"Type":"Faction","Name":"The Fuel Rats Mischief","FactionID":180149016816751322,"Bounty":2400,"Confirmed":false,"Hostile":true},{"Type":"Power","Name":"Aisling Duval","PowerID":200020,"Bounty":600,"Confirmed":false,"Hostile":false}]}
                """);
            var confirmation = Parse<CrimeConfirmedEvent>(crimeConfirmedSample);
            Assert.HasCount(1, confirmation.jurisdictions);
            Assert.AreEqual("Faction", confirmation.jurisdictions[0].type);
            Assert.HasCount(2, offence.jurisdictions);
            Assert.IsFalse(offence.jurisdictions[1].confirmed);
            Assert.AreEqual(600L, offence.jurisdictions[1].bounty);
        }

        [TestMethod]
        public void SyntheticConfirmationPreservesZeroMissingLocalizedAndFutureJurisdictions()
        {
            var confirmation = Parse<CrimeConfirmedEvent>("""
                {"timestamp":"2026-12-10T06:35:35Z","event":"CrimeConfirm","Jurisdictions":[{"Type":"Faction","Name":"$faction_PilotsFederation;","Name_Localised":"Pilots' Federation","ConfirmedBounty":0},{"Type":"Power","Name":"Aisling Duval","PowerID":200020,"ConfirmedFine":0},{"Type":"FutureAuthority","Name":"Example authority","ConfirmedBounty":3000000000}]}
                """);
            Assert.HasCount(3, confirmation.jurisdictions);
            Assert.AreEqual("$faction_PilotsFederation;", confirmation.jurisdictions[0].name);
            Assert.AreEqual("Pilots' Federation", confirmation.jurisdictions[0].localizedname);
            Assert.AreEqual(0L, confirmation.jurisdictions[0].confirmedbounty);
            Assert.IsNull(confirmation.jurisdictions[0].confirmedfine);
            Assert.AreEqual(200020L, confirmation.jurisdictions[1].powerid);
            Assert.AreEqual(0L, confirmation.jurisdictions[1].confirmedfine);
            Assert.IsNull(confirmation.jurisdictions[1].confirmedbounty);
            Assert.IsNull(confirmation.jurisdictions[1].localizedname);
            Assert.AreEqual("FutureAuthority", confirmation.jurisdictions[2].type);
            Assert.AreEqual(3000000000L, confirmation.jurisdictions[2].confirmedbounty);
        }

        [TestMethod]
        [DataRow(false)]
        [DataRow(true)]
        public void CapturedPayoffPreservesTierLimitAndExactJurisdictionAmounts(bool fromLoad)
        {
            var payoff = Parse<CrimePayoffEvent>("""
                {"timestamp":"2026-12-10T06:54:52Z","event":"CrimeBountyPayoff","WasGlobalPayoff":1,"MaxTierPaidOff":2,"Jurisdictions":[{"Type":"Faction","Name":"The Fuel Rats Mischief","FactionID":180149016816751322,"CrimeTier":2,"Bounty":316800,"Fine":3200},{"Type":"Power","Name":"Aisling Duval","PowerID":200020,"CrimeTier":2,"Bounty":79200,"Fine":800}]}
                """, fromLoad);
            Assert.AreEqual(1, payoff.wasglobalpayoff);
            Assert.AreEqual(2, payoff.maxtierpaidoff);
            Assert.HasCount(2, payoff.jurisdictions);
            Assert.AreEqual(180149016816751322UL, payoff.jurisdictions[0].factionid);
            Assert.AreEqual(316800L, payoff.jurisdictions[0].bounty);
            Assert.AreEqual(3200L, payoff.jurisdictions[0].fine);
            Assert.AreEqual(200020L, payoff.jurisdictions[1].powerid);
            Assert.AreEqual(79200L, payoff.jurisdictions[1].bounty);
            Assert.AreEqual(800L, payoff.jurisdictions[1].fine);
            Assert.AreEqual(2, payoff.jurisdictions[1].crimetier);
            Assert.IsInstanceOfType<CrimePayoffJurisdiction>(payoff.jurisdictions[0]);
        }

        [TestMethod]
        public void SyntheticPayoffPreservesExplicitZeroTierLimit()
        {
            var json = JObject.Parse(crimePayoffSample);
            json["MaxTierPaidOff"] = 0;
            var payoff = Parse<CrimePayoffEvent>(json.ToString());
            Assert.AreEqual(0, payoff.maxtierpaidoff);
        }

        [TestMethod]
        [DataRow(false)]
        [DataRow(true)]
        public void SyntheticPayoffPreservesRawValuesWithoutLegacyPaymentEvents(bool fromLoad)
        {
            // Keep this synthetic case independent of captured payments with a tier limit.
            // WasGlobalPayoff is deliberately 2; preserve the integer without boolean inference.
            var payoff = Parse<CrimePayoffEvent>("""
                {"timestamp":"2026-12-09T07:00:00Z","event":"CrimeBountyPayoff","WasGlobalPayoff":2,"Jurisdictions":[{"Type":"Faction","Name":"Example faction","FactionID":3932277478106,"CrimeTier":3,"Bounty":1000,"Fine":0},{"Type":"Power","Name":"Zemina Torval","PowerID":200120,"CrimeTier":0,"Bounty":0,"Fine":200}]}
                """, fromLoad);
            Assert.AreEqual(2, payoff.wasglobalpayoff);
            Assert.IsNull(payoff.maxtierpaidoff);
            Assert.HasCount(2, payoff.jurisdictions);
            Assert.AreEqual(3932277478106UL, payoff.jurisdictions[0].factionid);
            Assert.AreEqual(3, payoff.jurisdictions[0].crimetier);
            Assert.AreEqual(1000L, payoff.jurisdictions[0].bounty);
            Assert.AreEqual(0L, payoff.jurisdictions[0].fine);
            Assert.AreEqual(200120L, payoff.jurisdictions[1].powerid);
            Assert.IsNull(payoff.jurisdictions[1].factionid);
            Assert.AreEqual(0, payoff.jurisdictions[1].crimetier);
            Assert.AreEqual(0L, payoff.jurisdictions[1].bounty);
            Assert.AreEqual(200L, payoff.jurisdictions[1].fine);
        }

        [TestMethod]
        [DataRow(typeof(CrimeReportedEvent), "fine,bounty,confirmed,hostile", "confirmedfine,confirmedbounty,crimetier")]
        [DataRow(typeof(CrimeConfirmedEvent), "confirmedfine,confirmedbounty", "fine,bounty,confirmed,hostile,crimetier")]
        [DataRow(typeof(CrimePayoffEvent), "fine,bounty,crimetier", "confirmedfine,confirmedbounty,confirmed,hostile")]
        public void ScriptDefinitionsExposeSharedIdentityAndOnlyRelevantCrimeFields(Type eventType,
            string includedFields, string excludedFields)
        {
            var descriptors = new MetaVariables(eventType).Descriptors;
            var fields = descriptors.Where(d => d.KeysPath.Count == 3 && d.KeysPath[0] == "jurisdictions")
                .ToDictionary(d => d.KeysPath[  d.KeysPath.Count  -  1  ]);
            var jurisdictionFields = new[] { "type", "name", "localizedname", "factionid", "powerid", "Power" };
            foreach (var name in jurisdictionFields
                         .Concat(includedFields.Split(',')))
            {
                Assert.IsTrue(fields.ContainsKey(name), $"{eventType.Name} must document {name}.");
                Assert.IsFalse(string.IsNullOrWhiteSpace(fields[name].Description));
            }
            foreach (var name in excludedFields.Split(','))
            {
                Assert.IsFalse(fields.ContainsKey(name), $"{eventType.Name} must not expose unrelated {name}.");
            }
        }

        [TestMethod]
        [DataRow("CommitCrime")]
        [DataRow("CrimeConfirm")]
        [DataRow("CrimeBountyPayoff")]
        public void EventSpecificParsingDoesNotReadUnrelatedCrimeFields(string journalEvent)
        {
            // Unrelated future fields must not be parsed or mapped into this event's amounts.
            var entry = new JObject
            {
                ["Type"] = "Power", ["Name"] = "Aisling Duval", ["Name_Localised"] = "Localized power",
                ["PowerID"] = 200020,
                ["Fine"] = journalEvent == "CrimeConfirm" ? "unrelated" : 0,
                ["Bounty"] = journalEvent == "CrimeConfirm" ? "unrelated" : 3000000000L,
                ["ConfirmedFine"] = journalEvent == "CrimeConfirm" ? 0 : "unrelated",
                ["ConfirmedBounty"] = journalEvent == "CrimeConfirm" ? 3000000000L : "unrelated",
                ["Confirmed"] = journalEvent == "CommitCrime" ? false : "unrelated",
                ["Hostile"] = journalEvent == "CommitCrime" ? true : "unrelated",
                ["CrimeTier"] = journalEvent == "CrimeBountyPayoff" ? 0 : "unrelated"
            };
            var json = new JObject
            {
                ["timestamp"] = "2026-12-10T06:35:35Z", ["event"] = journalEvent,
                ["CrimeType"] = "assault", ["WasGlobalPayoff"] = 0,
                ["Jurisdictions"] = new JArray(entry)
            }.ToString();
            CrimeJurisdiction jurisdiction;
            switch (journalEvent)
            {
                case "CommitCrime":
                    var reported = Parse<CrimeReportedEvent>(json).jurisdictions.Single();
                    Assert.AreEqual(0L, reported.fine);
                    Assert.AreEqual(3000000000L, reported.bounty);
                    Assert.IsFalse(reported.confirmed);
                    Assert.IsTrue(reported.hostile);
                    jurisdiction = reported;
                    break;
                case "CrimeConfirm":
                    var confirmed = Parse<CrimeConfirmedEvent>(json).jurisdictions.Single();
                    Assert.AreEqual(0L, confirmed.confirmedfine);
                    Assert.AreEqual(3000000000L, confirmed.confirmedbounty);
                    jurisdiction = confirmed;
                    break;
                default:
                    var payoff = Parse<CrimePayoffEvent>(json).jurisdictions.Single();
                    Assert.AreEqual(0L, payoff.fine);
                    Assert.AreEqual(3000000000L, payoff.bounty);
                    Assert.AreEqual(0, payoff.crimetier);
                    jurisdiction = payoff;
                    break;
            }
            Assert.AreEqual("Power", jurisdiction.type);
            Assert.AreEqual("Aisling Duval", jurisdiction.name);
            Assert.AreEqual("Localized power", jurisdiction.localizedname);
            Assert.AreEqual(200020L, jurisdiction.powerid);
            Assert.IsNull(jurisdiction.factionid);
            Assert.AreEqual(Power.AislingDuval, jurisdiction.Power);
        }
    }
}
