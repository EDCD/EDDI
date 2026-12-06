using EddiEvents;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using System.Reflection;

namespace Tests
{
    [TestClass, TestCategory("UnitTests")]
    public class EventRegistryTests
    {
        [TestMethod]
        public void EventMetadataFieldsAreStatic()
        {
            var metadataNames = new[] { "NAME", "DESCRIPTION", "DEFAULT", "SAMPLES", "SAMPLE" };
            foreach (var type in typeof(Event).Assembly.GetTypes())
            {
                if (type.IsAbstract || !type.IsSubclassOf(typeof(Event))) { continue; }

                foreach (var name in metadataNames)
                {
                    var field = type.GetField(name, BindingFlags.Public | BindingFlags.Instance | BindingFlags.Static);
                    if (field != null)
                    {
                        Assert.IsTrue(field.IsStatic, $"{type.Name}.{name} must be static because the event registry reads metadata without an event instance.");
                    }
                }
            }
        }

        [TestMethod]
        public void RegistryLoadsDockedEventAndSamples()
        {
            Assert.AreEqual(typeof(DockedEvent), Events.TypeByName(DockedEvent.NAME));
            Assert.AreEqual(DockedEvent.DESCRIPTION, Events.DescriptionByName(DockedEvent.NAME));
            var sample = Events.SampleByName(DockedEvent.NAME) as string;
            Assert.IsFalse(string.IsNullOrEmpty(sample));
            CollectionAssert.Contains(DockedEvent.SAMPLES, sample);
        }
    }
}
