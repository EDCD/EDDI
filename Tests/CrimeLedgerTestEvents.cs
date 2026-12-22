using EddiEvents;
using EddiJournalMonitor;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Newtonsoft.Json.Linq;
using System;
using System.Linq;

namespace Tests
{
    internal static class CrimeLedgerTestEvents
    {
        internal static Event Parse(string json)
        {
            var data = JObject.Parse(json);
            data["timestamp"] ??= new DateTime(2026, 12, 14, 2, 27, 39, DateTimeKind.Utc);
            var events = JournalMonitor.ParseJournalEntry(data.ToString());
            Assert.HasCount(1, events, "Expected a typed event for " + data["event"]);
            Assert.IsFalse(events.Single() is UnhandledEvent, "Parser rejected " + data);
            return events.Single();
        }
    }
}
