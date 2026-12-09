using Cottle;
using EddiDataDefinitions;
using EddiEvents;
using MathNet.Numerics.Distributions;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Reflection;
using System.Runtime.CompilerServices;
using Utilities;
using Utilities.MetaVariables;

namespace Tests.Probability
{
    [TestClass, TestCategory("UnitTests")]
    public class BodyProbabilityTests
    {
        private static readonly string[] ProbabilityProperties =
        [
            "massprobability", "radiusprobability", "tempprobability", "orbitalperiodprobability",
            "semimajoraxisprobability", "eccentricityprobability", "inclinationprobability",
            "periapsisprobability", "rotationalperiodprobability", "tiltprobability", "densityprobability",
            "ageprobability", "absolutemagnitudeprobability", "gravityprobability", "pressureprobability",
            "ageupperprobability", "eccentricityupperprobability", "orbitaldurationprobability",
            "rotationaldurationprobability"
        ];

        [TestMethod]
        [DataRow(typeof(StarClass))]
        [DataRow(typeof(PlanetClass))]
        public void ClassFrequencyDescriptionsAreDistinctFromMeasurementPercentages(Type type)
        {
            var member = type.GetProperty("percentage");
            Assert.AreEqual(typeof(decimal?), member.PropertyType);
            var attribute = member.GetCustomAttribute<PublicAPIAttribute>();
            Assert.IsNotNull(attribute);
            Assert.Contains( "0–100", attribute.Description);
            Assert.Contains( "class frequency", attribute.Description);
            Assert.Contains( "not a within-class measurement", attribute.Description);
            var metadata = new MetaVariables(type, null, 0);
            Assert.AreEqual(attribute.Description, metadata.Results.AsCottleVariables().Single(v => v.key == "percentage").description);
            foreach (var distribution in type.GetProperties().Where(p => typeof(IUnivariateDistribution).IsAssignableFrom(p.PropertyType)))
                Assert.IsNull(distribution.GetCustomAttribute<PublicAPIAttribute>(), distribution.Name);
        }

        [TestMethod]
        [DataRow("starClass", typeof(StarClass))]
        [DataRow("planetClass", typeof(PlanetClass))]
        public void ClassFrequencyDescriptionsAreDiscoverableThroughTheBody(string property, Type classType)
        {
            var metadata = new MetaVariables(typeof(Body), null, 2);
            var expected = classType.GetProperty("percentage").GetCustomAttribute<PublicAPIAttribute>().Description;
            var descriptor = metadata.Descriptors.Single(d => d.KeysPath.SequenceEqual(new[] { property, "percentage" }));
            Assert.AreEqual(expected, descriptor.Description);
            Assert.AreEqual(typeof(decimal), descriptor.VariableType);
            Assert.DoesNotContain( d => d.KeysPath[0] == property
                && d.KeysPath.Any(k => k.EndsWith("distribution", StringComparison.Ordinal)), metadata.Descriptors);
        }

        [TestMethod]
        [DataRow(typeof(StarScannedEvent))]
        [DataRow(typeof(BodyScannedEvent))]
        [DataRow(typeof(BodyMappedEvent))]
        public void ExistingEventProbabilityAliasesPublishTheSameContractAsTheBody(Type type)
        {
            var metadata = new MetaVariables(type, null, 0);
            var members = type.GetProperties().Where(p => p.Name.EndsWith("probability", StringComparison.Ordinal)).ToArray();
            var expectedNames = ProbabilityProperties.Where(name => type == typeof(StarScannedEvent)
                ? name is not ("gravityprobability" or "pressureprobability")
                : name is not ("ageprobability" or "ageupperprobability" or "absolutemagnitudeprobability")).ToArray();
            CollectionAssert.AreEquivalent(expectedNames, members.Select(m => m.Name).ToArray());
            foreach (var member in members)
            {
                var bodyMember = typeof(Body).GetProperty(member.Name);
                Assert.IsNotNull(bodyMember, member.Name);
                Assert.AreEqual(typeof(decimal?), member.PropertyType, member.Name);
                var expected = bodyMember.GetCustomAttribute<PublicAPIAttribute>()?.Description;
                Assert.IsFalse(string.IsNullOrWhiteSpace(expected), member.Name);
                Assert.AreEqual(expected, member.GetCustomAttribute<PublicAPIAttribute>()?.Description, member.Name);
                var descriptor = metadata.Descriptors.Single(d => d.SourceType == type && d.SourceMemberName == member.Name);
                Assert.AreEqual(typeof(decimal), descriptor.VariableType, member.Name);
                Assert.AreEqual(expected, descriptor.Description, member.Name);
                Assert.AreEqual(expected, metadata.Results.AsCottleVariables().Single(v => v.key == member.Name).description, member.Name);
            }
        }

        [TestMethod]
        [DataRow(typeof(StarScannedEvent))]
        [DataRow(typeof(BodyScannedEvent))]
        [DataRow(typeof(BodyMappedEvent))]
        public void NewEventProbabilitiesMatchTheSubjectAndAreDirectlyAvailableInCottle(Type type)
        {
            var subject = new Body { bodyname = "Test", systemname = "Test", age = 2,
                stellarclass = type == typeof(StarScannedEvent) ? "WC" : null,
                planetClass = PlanetClass.MetalRichBody, eccentricity = .163897M,
                orbitalperiod = 100, rotationalperiod = 2 };
            var timestamp = new DateTime(2026, 12, 8, 0, 0, 0, DateTimeKind.Utc);
            var mapped = new BodyMappedEvent(timestamp, "Test", 1, 3, 4);
            mapped.ResolveBody(subject);
            object source = type == typeof(StarScannedEvent) ? new StarScannedEvent(timestamp, "Detailed", subject)
                : type == typeof(BodyScannedEvent) ? new BodyScannedEvent(timestamp, "Detailed", subject) : mapped;
            var strings = new[] { "ageupperprobability", "eccentricityupperprobability", "orbitaldurationprobability", "rotationaldurationprobability" };
            var names = strings
                .Where(name => type == typeof(StarScannedEvent) || name != "ageupperprobability").ToArray();
            foreach (var name in names)
            {
                var expected = (decimal?)typeof(Body).GetProperty(name).GetValue(subject);
                Assert.IsNotNull(expected, name);
                Assert.AreEqual(expected, type.GetProperty(name).GetValue(source), name);
                AssertCottleEventAlias(source, name, expected);
            }
            // A defined zero must remain distinguishable from an unavailable measurement.
            subject.orbitalperiod = 0;
            Assert.AreEqual(0M, type.GetProperty("orbitaldurationprobability").GetValue(source));
            AssertCottleEventAlias(source, "orbitaldurationprobability", 0M);
            subject.age = null;
            subject.eccentricity = null;
            subject.orbitalperiod = null;
            subject.rotationalperiod = null;
            foreach (var name in names)
            {
                Assert.IsNull(type.GetProperty(name).GetValue(source), name);
                AssertCottleEventAlias(source, name, null);
            }
        }

        private static void AssertCottleEventAlias(object source, string property, decimal? expected)
        {
            const BindingFlags flags = BindingFlags.Instance | BindingFlags.Public;
            var value = source switch
            {
                StarScannedEvent star => Value.FromReflection(star, flags),
                BodyScannedEvent planet => Value.FromReflection(planet, flags),
                BodyMappedEvent mapped => Value.FromReflection(mapped, flags),
                _ => throw new ArgumentOutOfRangeException(nameof(source))
            };
            var template = expected.HasValue
                ? "{if defined(event." + property + ") && event." + property + " = expected:match|else:mismatch}"
                : "{if defined(event." + property + "):mismatch|else:match}";
            var variables = new Dictionary<Value, Value>
            {
                ["event"] = value,
                ["expected"] = Value.FromNumber((double)expected.GetValueOrDefault())
            };
            Assert.AreEqual("match", Document.CreateDefault(template).DocumentOrThrow.Render(Context.CreateBuiltin(variables)),
                source.GetType().Name + "." + property);
        }

        [TestMethod]
        [DataRow("orbitalperiod")]
        [DataRow("rotationalperiod")]
        public void StellarPeriodAliasMetadataUsesTheSameDayUnitsAsTheBody(string property)
        {
            var attribute = typeof(StarScannedEvent).GetProperty(property).GetCustomAttribute<PublicAPIAttribute>();
            Assert.Contains( "Earth days", attribute.Description);
            Assert.Contains( "days", typeof(Body).GetProperty(property).GetCustomAttribute<PublicAPIAttribute>().Description);
            var variables = new MetaVariables(typeof(StarScannedEvent), null, 0).Results.AsCottleVariables();
            Assert.AreEqual(attribute.Description, variables.Single(v => v.key == property).description);
        }

        [TestMethod]
        [DataRow("continuous")]
        [DataRow("discrete")]
        [DataRow("mixed")]
        [DataRow("quantized")]
        public void IsolatedStarAndPlanetModelsShareAllProbabilityCalculationRules(string family)
        {
            // Avoid constructors: both class types register constructed instances in shared catalogs.
            // These isolated models exercise the shared calculation boundary without touching those catalogs.
            var star = (StarClass)RuntimeHelpers.GetUninitializedObject(typeof(StarClass));
            var planet = (PlanetClass)RuntimeHelpers.GetUninitializedObject(typeof(PlanetClass));
            foreach (var model in new object[] { star, planet })
                foreach (var property in new[] { "eccentricitydistribution", "orbitalperioddistribution", "rotationalperioddistribution" })
                    model.GetType().GetProperty(property).SetValue(model, Distribution(family));

            foreach (var value in new[] { -2M, -1M, 0M, .25M, .5M, .75M, 1M, 2M })
            {
                Assert.AreEqual(Utilities.Probability.CumulativeP(star.eccentricitydistribution, value),
                    Utilities.Probability.CumulativeP(planet.eccentricitydistribution, value), $"{family} lower at {value}");
                Assert.AreEqual(Utilities.Probability.UpperTailP(star.eccentricitydistribution, value),
                    Utilities.Probability.UpperTailP(planet.eccentricitydistribution, value), $"{family} upper at {value}");
                Assert.AreEqual(Utilities.Probability.CumulativeAbsoluteP(star.orbitalperioddistribution, value),
                    Utilities.Probability.CumulativeAbsoluteP(planet.orbitalperioddistribution, value), $"{family} orbit duration at {value}");
                Assert.AreEqual(Utilities.Probability.CumulativeAbsoluteP(star.rotationalperioddistribution, value),
                    Utilities.Probability.CumulativeAbsoluteP(planet.rotationalperioddistribution, value), $"{family} rotation duration at {value}");
                var lower = Utilities.Probability.CumulativeP(star.eccentricitydistribution, value).Value;
                var upper = Utilities.Probability.UpperTailP(star.eccentricitydistribution, value).Value;
                Assert.IsTrue(lower >= 0 && lower <= 100 && upper >= 0 && upper <= 100);
                Assert.IsGreaterThanOrEqualTo( 100M - .000000000001M, lower + upper, $"Lost equal values for {family} at {value}");
            }
            var checkpoint = family switch
            {
                "continuous" => (Value: 0M, Lower: 50.0, Upper: 50.0, Duration: 0.0),
                "discrete" => (Value: 0M, Lower: 100.0, Upper: 100.0, Duration: 100.0),
                "mixed" => (Value: 0M, Lower: 80.0, Upper: 80.0, Duration: 60.0),
                _ => (Value: .5M, Lower: 200.0 / 3, Upper: 200.0 / 3, Duration: 200.0 / 3)
            };
            // Independent analytical values prevent equal results from merely hiding a shared error.
            foreach (var distribution in new[] { star.eccentricitydistribution, planet.eccentricitydistribution })
            {
                Assert.AreEqual(checkpoint.Lower, (double)Utilities.Probability.CumulativeP(distribution, checkpoint.Value).Value, 1e-12);
                Assert.AreEqual(checkpoint.Upper, (double)Utilities.Probability.UpperTailP(distribution, checkpoint.Value).Value, 1e-12);
                Assert.AreEqual(checkpoint.Duration, (double)Utilities.Probability.CumulativeAbsoluteP(distribution, checkpoint.Value).Value, 1e-12);
            }
        }

        [TestMethod]
        public void BodySelectsStellarAndPlanetaryEccentricityUpperPercentages()
        {
            var star = new Body { stellarclass = "M", eccentricity = .278661M };
            // Historical M-star normal model evaluated at the representative scan measurement.
            Assert.AreEqual(13.50117731389551, (double)star.eccentricityupperprobability.Value, 1e-10);
            var planet = new Body { planetClass = PlanetClass.EarthLikeBody, eccentricity = 0 };
            Assert.AreEqual(100M, planet.eccentricityupperprobability);
            star.eccentricity = null;
            planet.eccentricity = null;
            Assert.IsNull(star.eccentricityupperprobability);
            Assert.IsNull(planet.eccentricityupperprobability);
        }

        [TestMethod]
        public void UnsupportedStarAndPlanetMeasurementsRemainUnavailable()
        {
            var star = new Body { stellarclass = "M", gravity = 1, pressure = 1 };
            Assert.IsNull(star.gravityprobability);
            Assert.IsNull(star.pressureprobability);
            var planet = new Body { planetClass = PlanetClass.EarthLikeBody, age = 2, absolutemagnitude = 1 };
            Assert.IsNull(planet.ageprobability);
            Assert.IsNull(planet.ageupperprobability);
            Assert.IsNull(planet.absolutemagnitudeprobability);
        }

        private static IUnivariateDistribution Distribution(string family) => family switch
        {
            "continuous" => new ContinuousUniform(-1, 1),
            "discrete" => new DiscreteUniform(0, 0),
            "mixed" => new MixtureDistribution(.6, new DiscreteUniform(0, 0), new ContinuousUniform(-1, 1)),
            "quantized" => new FittedDistribution(FittedDistributionFamily.Uniform, [], lower: 0, upper: 1, recordingQuantum: .25),
            _ => throw new ArgumentOutOfRangeException(nameof(family))
        };
        [TestMethod]
        [DataRow("WC", "98.2571428571", "1.7428571429")]
        [DataRow("WN", "99.4053250439", "0.5946749561")]
        [DataRow("WNC", "99.5219885277", "0.4780114723")]
        [DataRow("WO", "100", "0")]
        [DataRow("AEBE", "3.97875141606", "96.02124858394")]
        public void AgeTailsIncludeTiesWithoutRedefiningLegacyPercentiles(string stellarClass, string zeroPercent, string olderPercent)
        {
            var body = new Body { stellarclass = stellarClass, age = 0 };
            Assert.AreEqual(double.Parse(zeroPercent, CultureInfo.InvariantCulture), (double)body.ageprobability.Value, 1e-8);
            Assert.AreEqual(100M, body.ageupperprobability);
            body.age = 2;
            Assert.AreEqual(100M, body.ageprobability);
            Assert.AreEqual(double.Parse(olderPercent, CultureInfo.InvariantCulture), (double)body.ageupperprobability.Value, 1e-8);
            body.age = null;
            Assert.IsNull(body.ageprobability);
            Assert.IsNull(body.ageupperprobability);
        }

        [TestMethod]
        public void FittedPlanetTiesAreIncludedInBothTails()
        {
            var body = new Body { planetClass = PlanetClass.SudarskyClassVGasGiant, eccentricity = .01M };
            // The accepted Class V sample has 1156/14887 bodies tied at exactly .01.
            Assert.IsGreaterThan( 107M, (body.eccentricityprobability + body.eccentricityupperprobability) ?? 0);
            Assert.IsGreaterThanOrEqualTo( 7.7M, body.eccentricityupperprobability ?? 0);
            body.eccentricity = 0;
            Assert.AreEqual(100M, body.eccentricityupperprobability);
            var grid = new FittedDistribution(FittedDistributionFamily.Uniform, Array.Empty<double>(),
                lower: 0, upper: 1, recordingQuantum: .01);
            Assert.IsGreaterThan( 100M, (Utilities.Probability.CumulativeP(grid, .99M) + Utilities.Probability.UpperTailP(grid, .99M)) ?? 0);
        }

        [TestMethod]
        [DataRow("0.163897", 97, 3)]
        [DataRow("0.192938", 99, 1)]
        [DataRow("0.223244", 99.9, .1)]
        public void QuantizedEccentricityRetainsTiesAtReportSeverityBoundaries(string eccentricity, double lowerThreshold, double upperThreshold)
        {
            var body = new Body { planetClass = PlanetClass.MetalRichBody,
                eccentricity = decimal.Parse(eccentricity, CultureInfo.InvariantCulture) };
            Assert.IsGreaterThan( (decimal)lowerThreshold, body.eccentricityprobability ?? 0);
            Assert.IsGreaterThanOrEqualTo( (decimal)upperThreshold, body.eccentricityupperprobability ?? 0);
        }

        [TestMethod]
        public void PlanetDurationPercentilesIgnoreDirectionWhileLegacyPercentilesRemainSigned()
        {
            var body = new Body { planetClass = PlanetClass.EarthLikeBody, orbitalperiod = 100, rotationalperiod = 2 };
            var orbit = body.orbitaldurationprobability;
            var rotation = body.rotationaldurationprobability;
            // Independent checkpoints from the reference models, not the Body duration getters.
            Assert.AreEqual(32.30383735083463, (double)orbit.Value, 1e-10);
            Assert.AreEqual(46.24494130277335, (double)rotation.Value, 1e-10);
            var signedOrbit = body.orbitalperiodprobability;
            var signedRotation = body.rotationalperiodprobability;
            body.orbitalperiod = -100;
            body.rotationalperiod = -2;
            Assert.AreEqual(orbit, body.orbitaldurationprobability);
            Assert.AreEqual(rotation, body.rotationaldurationprobability);
            Assert.AreEqual(0M, body.orbitalperiodprobability);
            Assert.AreEqual(0M, body.rotationalperiodprobability);
            Assert.IsGreaterThan( body.orbitalperiodprobability ?? 0, signedOrbit ?? 0 );
            Assert.IsGreaterThan( body.rotationalperiodprobability ?? 0, signedRotation ?? 0 );
            Assert.AreEqual(-100M, body.orbitalperiod);
            Assert.AreEqual(-2M, body.rotationalperiod);
        }

        [TestMethod]
        public void StellarDurationPercentilesIgnoreDirectionWhileLegacyPercentilesRemainSigned()
        {
            var body = new Body { stellarclass = "M", orbitalperiod = 100, rotationalperiod = 2 };
            var orbit = body.orbitaldurationprobability;
            var rotation = body.rotationaldurationprobability;
            Assert.AreEqual(.0027414068174580475, (double)orbit.Value, 1e-12);
            Assert.AreEqual(49.16599380115492, (double)rotation.Value, 1e-10);
            var signedOrbit = body.orbitalperiodprobability;
            var signedRotation = body.rotationalperiodprobability;
            body.orbitalperiod = -100;
            body.rotationalperiod = -2;
            Assert.AreEqual(orbit, body.orbitaldurationprobability);
            Assert.AreEqual(rotation, body.rotationaldurationprobability);
            Assert.IsGreaterThan( body.orbitalperiodprobability ?? 0, signedOrbit ?? 0 );
            Assert.IsGreaterThan( body.rotationalperiodprobability ?? 0, signedRotation ?? 0 );
            Assert.AreEqual(Utilities.Probability.CumulativeP(StarClass.M.rotationalperioddistribution, -2), body.rotationalperiodprobability);
            body.orbitalperiod = null;
            Assert.IsNull(body.orbitalperiodprobability);
            Assert.IsNull(body.orbitaldurationprobability);
            body.stellarclass = null;
            body.planetClass = PlanetClass.None;
            Assert.IsNull(body.rotationalperiodprobability);
            Assert.IsNull(body.rotationaldurationprobability);
        }

        [TestMethod]
        public void CalibratedPlanetAndHistoricalStarModelsUseBodyUnits()
        {
            var auInLightSeconds = (double)Constants.astronomicalUnitsMeters / Constants.lightSpeedMetersPerSecond;
            // Independent accepted-CDF checkpoint, evaluated at one AU in Body light seconds.
            Assert.AreEqual(.6821218842070843, PlanetClass.EarthLikeBody.semimajoraxisdistribution.CumulativeDistribution(auInLightSeconds), 1e-12);
            Assert.AreEqual(new Normal(62.3285, 122.0310).CumulativeDistribution(1), StarClass.M.semimajoraxisdistribution.CumulativeDistribution(auInLightSeconds), 1e-12);
            Assert.AreEqual(.9030375110213458, PlanetClass.EarthLikeBody.tiltdistribution.CumulativeDistribution(28.705), 1e-12);
            Assert.AreEqual(new Normal(.0077326, 1.7308).CumulativeDistribution(.5), StarClass.Y.tiltdistribution.CumulativeDistribution(.5 * 180 / Math.PI), 1e-12);
            Assert.IsNull(PlanetClass.None.tiltdistribution);
        }
    }
}
