using Cottle;
using EddiDataDefinitions;
using EddiScriptResolverService;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text.RegularExpressions;

namespace Tests.Probability
{
    // These fixtures are the reviewable EDDI Dev scripts, not replacements for the shipped personality.
    [TestClass, TestCategory("UnitTests")]
    public class ProbabilityReportTests
    {
        private static string Template(string report)
        {
            using var stream = typeof(ProbabilityReportTests).Assembly.GetManifestResourceStream($"Tests.ProbabilityReports.{report}.cottle");
            Assert.IsNotNull(stream);
            using var reader = new StreamReader(stream);
            return reader.ReadToEnd();
        }

        private static Dictionary<Value, Value> BodyValues() => new()
        {
            ["name"] = "Test", ["bodyname"] = "Test", ["shortname"] = "Test", ["systemname"] = "Test",
            ["stellarclass"] = "M", ["landable"] = 1,
            ["solarmass"] = 1, ["earthmass"] = 1, ["radius"] = 6371, ["solarradius"] = 1,
            ["temperature"] = 300, ["gravity"] = 1, ["density"] = 1,
            ["rotationalperiod"] = 1, ["orbitalperiod"] = 1
        };

        private static string ProbabilityName(string property) => property switch
        {
            "orbitalperiod" => "orbitaldurationprobability",
            "rotationalperiod" => "rotationaldurationprobability",
            _ => property + "probability"
        };

        private static string Render(string report, Value body, params string[] preferences)
            => RenderTemplate(Template(report), body, false, preferences);

        [System.Diagnostics.CodeAnalysis.SuppressMessage( "Performance", "SYSLIB1045:Convert to 'GeneratedRegexAttribute'.", Justification = "Tests" )]
        private static string RenderTemplate(string template, Value body, bool emitOccasionalText, params string[] preferences)
        {
            var enabled = preferences.ToHashSet();
            template = Regex.Replace(template, @"\{set (report\w+) to [01]\}",
                m => "{set " + m.Groups[1].Value + " to " + (enabled.Contains(m.Groups[1].Value) ? "1" : "0") + "}");
            // Keep the real parser, optimizer, reflection mapping and EDDI whitespace configuration.
            // Isolate data lookup, pronunciation and random wording from the probability decisions.
            var vars = new Dictionary<Value, Value>
            {
                ["BodyDetails"] = Value.FromFunction(Function.CreateNativeMinMax((runtime, args, writer) => body, 1, 2)),
                ["Approximate"] = Value.FromFunction(Function.CreateNative1((runtime, arg, writer) => arg.AsString)),
                ["OneOf"] = Value.FromFunction(Function.CreateNativeVariadic((runtime, args, writer) => args[0])),
                ["Occasionally"] = Value.FromFunction(Function.CreateNative2((runtime, frequency, arg, writer) => emitOccasionalText ? arg : "")),
                ["List"] = Value.FromFunction(Function.CreateNative1((runtime, arg, writer) => string.Join(", ", arg.Fields.Select(f => f.Value.AsString)))),
                ["SpellOut"] = Value.FromFunction(Function.CreateNative1((runtime, arg, writer) => arg)),
                ["StartsWithVowel"] = Value.FromFunction(Function.CreateNative1((runtime, arg, writer) => 1)),
                ["PronounceForContext"] = Value.FromFunction(Function.CreateNativeMinMax((runtime, args, writer) => args[0], 1, 2)),
                // Preserve the development script's existing diagnostic output, including its capitalized function name.
                ["Round"] = Value.FromFunction(Function.CreateNative2((runtime, arg, digits, writer) => arg))
            };
            var document = Document.CreateDefault(template, ScriptResolver.documentConfiguration).DocumentOrThrow;
            return Utilities.GeneratedRegex.WhiteSpaceRegex().Replace(document.Render(Context.CreateBuiltin(vars)), " ").Trim();
        }

        [TestMethod]
        [DataRow("O", true, false, false)]
        [DataRow("B", true, false, false)]
        [DataRow("A", true, false, false)]
        [DataRow("F", true, false, false)]
        [DataRow("G", true, false, false)]
        [DataRow("K", true, false, false)]
        [DataRow("M", true, false, false)]
        [DataRow("W", false, true, false)]
        [DataRow("WC", false, true, false)]
        [DataRow("WN", false, true, false)]
        [DataRow("WNC", false, true, false)]
        [DataRow("WO", false, true, false)]
        [DataRow("L", false, false, true)]
        [DataRow("T", false, false, true)]
        [DataRow("Y", false, false, true)]
        [DataRow("TTS", false, false, false)]
        [DataRow("AEBE", false, false, false)]
        [DataRow("DA", false, false, false)]
        [DataRow("DAB", false, false, false)]
        [DataRow("N", false, false, false)]
        [DataRow("H", false, false, false)]
        [DataRow("SuperMassiveBlackHole", false, false, false)]
        [DataRow("X", false, false, false)]
        [DataRow("Unrecognised", false, false, false)]
        public void StellarClassificationKeepsListsSeparateFromOutputValues(
            string stellarClass, bool mainSequence, bool fastBurning, bool brownDwarf)
        {
            var body = BodyValues();
            body["stellarclass"] = stellarClass;
            body["massprobability"] = 0; // Ensure the complete report reaches its speaking branch.
            var template = Template("StarReport")
                + " [classification:{type(mainsequence)},{type(fastburning)},{len(mainSequenceClasses)},{len(fastBurningClasses)}]";
            foreach (var emit in new[] { false, true })
            {
                var output = RenderTemplate(template, Value.FromDictionary(body), emit, "reportMass");
                var endOfOpening = output.IndexOf(" is ", StringComparison.Ordinal);
                Assert.IsGreaterThanOrEqualTo( 0, endOfOpening, stellarClass + ": " + output);
                var opening = output[..endOfOpening];
                Assert.AreEqual(mainSequence && emit, opening.Contains("main sequence"), stellarClass);
                Assert.AreEqual(fastBurning && emit, opening.Contains("fast burning"), stellarClass);
                Assert.AreEqual(brownDwarf, opening.Contains("brown dwarf"), stellarClass);
                Assert.IsTrue(output.EndsWith(" [classification:string,number,7,5]", StringComparison.Ordinal),
                    stellarClass + ": " + output);
            }
        }

        [TestMethod]
        [DataRow("WC", 0)]
        [DataRow("WN", 0)]
        [DataRow("WNC", 0)]
        [DataRow("WO", 0)]
        [DataRow("AEBE", 2)]
        public void CommonAgeGroupsAreNotReportedAsExceptionallyOld(string stellarClass, int age)
        {
            var body = new Body { bodyname = "Test", systemname = "Test", stellarclass = stellarClass, age = age };
            Assert.AreEqual("", Render("StarReport", Value.FromReflection(body, BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic), "reportAge"));
        }

        [TestMethod]
        [DataRow("WC")]
        [DataRow("WN")]
        [DataRow("WNC")]
        public void UncommonOlderWolfRayetGroupUsesClassRelativeRarity(string stellarClass)
        {
            var body = new Body { bodyname = "Test", systemname = "Test", stellarclass = stellarClass, age = 2 };
            var output = Render("StarReport", Value.FromReflection(body, BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic), "reportAge");
            Assert.Contains( "an unusually old age for its stellar class, at 2000000 years", output);
            Assert.DoesNotContain( "incredibly old", output );
        }

        [TestMethod]
        [DataRow("TTS")]
        [DataRow("G")]
        [DataRow("AEBE")]
        public void UnusuallyYoungZeroAgeMeansLessThanOneMillionYears(string stellarClass)
        {
            var body = new Body { bodyname = "Test", systemname = "Test", stellarclass = stellarClass, age = 0 };
            var output = Render("StarReport", Value.FromReflection(body, BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic), "reportAge");
            Assert.Contains( "young age for its stellar class, at less than one million years", output);
            Assert.DoesNotContain( "0 years", output );
            Assert.DoesNotContain( "old age", output );
        }

        [TestMethod]
        public void MissingAndInvalidAgesAreSilent()
        {
            foreach (var age in new long?[] { null, -1 })
            {
                var body = new Body { bodyname = "Test", systemname = "Test", stellarclass = "G", age = age };
                Assert.AreEqual("", Render("StarReport", Value.FromReflection(body, BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic), "reportAge"));
            }
        }

        [TestMethod]
        public void ZeroAgeProbabilityAndMissingUpperTailRemainDistinct()
        {
            var body = BodyValues();
            body["age"] = 0;
            body["ageprobability"] = 0;
            Assert.Contains( "an incredibly young age for its stellar class, at less than one million years",
Render("StarReport", Value.FromDictionary(body), "reportAge"));
            body["age"] = 2;
            body["ageprobability"] = 100;
            Assert.AreEqual("", Render("StarReport", Value.FromDictionary(body), "reportAge"));
            body["ageupperprobability"] = 0;
            Assert.Contains( "an incredibly old age for its stellar class, at 2000000 years",
Render("StarReport", Value.FromDictionary(body), "reportAge"));
        }

        [TestMethod]
        public void NonzeroContinuousAgeRetainsYoungAndOldThresholdDescriptions()
        {
            var body = BodyValues();
            body["age"] = 100;
            body["ageprobability"] = Value.FromNumber(.05);
            Assert.Contains( "an extremely young age for its stellar class, at 100000000 years",
Render("StarReport", Value.FromDictionary(body), "reportAge"));
            body["ageprobability"] = 100;
            body["ageupperprobability"] = Value.FromNumber(.05);
            Assert.Contains( "an extremely old age for its stellar class, at 100000000 years",
Render("StarReport", Value.FromDictionary(body), "reportAge"));
        }

        [TestMethod]
        [DataRow("StarReport", "mass", "reportMass", "incredibly low solar mass")]
        [DataRow("StarReport", "radius", "reportRadius", "incredibly low radius")]
        [DataRow("StarReport", "temp", "reportTemps", "incredibly low surface temperature")]
        [DataRow("StarReport", "density", "reportDensity", "incredibly low average density")]
        [DataRow("StarReport", "absolutemagnitude", "reportAbsMagnitude", "incredible brilliance")]
        [DataRow("StarReport", "rotationalperiod", "reportRotation", "incredibly rapid rate of rotation")]
        [DataRow("BodyReportSummary", "mass", "reportMass", "incredibly low mass")]
        [DataRow("BodyReportSummary", "radius", "reportRadius", "incredibly low radius")]
        [DataRow("BodyReportSummary", "temp", "reportTemperature", "incredibly low surface temperature")]
        [DataRow("BodyReportSummary", "density", "reportDensity", "incredibly low density")]
        [DataRow("BodyReportSummary", "gravity", "reportGravity", "incredibly low gravity")]
        [DataRow("BodyReportSummary", "rotationalperiod", "reportRapidRotation", "incredibly short rotational period")]
        [DataRow("BodyReportSummary", "orbitalperiod", "reportInterestingOrbits", "incredibly fast")]
        public void ZeroProbabilityIsReportedButMissingProbabilityAndDisabledPreferenceAreSilent(
            string report, string property, string preference, string expected)
        {
            var body = BodyValues();
            Assert.AreEqual("", Render(report, Value.FromDictionary(body), preference));
            body[ProbabilityName(property)] = 0;
            Assert.Contains( expected, Render(report, Value.FromDictionary(body), preference));
            Assert.AreEqual("", Render(report, Value.FromDictionary(body)));
        }

        [TestMethod]
        [DataRow("StarReport", "mass", "reportMass", "high solar mass")]
        [DataRow("StarReport", "radius", "reportRadius", "high solar radius")]
        [DataRow("StarReport", "temp", "reportTemps", "high surface temperature")]
        [DataRow("StarReport", "density", "reportDensity", "high average density")]
        [DataRow("BodyReportSummary", "mass", "reportMass", "high mass")]
        [DataRow("BodyReportSummary", "radius", "reportRadius", "high radius")]
        [DataRow("BodyReportSummary", "temp", "reportTemperature", "high surface temperature")]
        [DataRow("BodyReportSummary", "density", "reportDensity", "high density")]
        [DataRow("BodyReportSummary", "gravity", "reportGravity", "high gravity")]
        [DataRow("BodyReportSummary", "inclination", "reportInterestingOrbits", "inclined")]
        public void ExistingHighPercentileAssessmentsRetainTheirThresholds(string report, string property, string preference, string expected)
        {
            var body = BodyValues();
            Assert.AreEqual("", Render(report, Value.FromDictionary(body), preference));
            body[property + "probability"] = 50;
            Assert.AreEqual("", Render(report, Value.FromDictionary(body), preference));
            body[property + "probability"] = 100;
            Assert.Contains( "incredibly " + expected, Render(report, Value.FromDictionary(body), preference));
        }

        [TestMethod]
        public void EccentricityHighAssessmentRequiresTheInclusiveUpperPercentage()
        {
            var body = BodyValues();
            body["eccentricityprobability"] = 100;
            Assert.AreEqual("", Render("BodyReportSummary", Value.FromDictionary(body), "reportInterestingOrbits"));
            body["eccentricityupperprobability"] = 100;
            Assert.AreEqual("", Render("BodyReportSummary", Value.FromDictionary(body), "reportInterestingOrbits"));
            body["eccentricityupperprobability"] = 0;
            Assert.Contains( "incredibly elliptical", Render("BodyReportSummary", Value.FromDictionary(body), "reportInterestingOrbits"));
        }

        [TestMethod]
        [DataRow("0", "incredibly slow")]
        [DataRow("0.1", "extremely slow")]
        [DataRow("1", "unusually slow")]
        [DataRow("3", "a slow")]
        [DataRow("5", "")]
        public void SlowRotationChecksTheRarestTierFirst(string probability, string expected)
        {
            var body = BodyValues();
            body["rotationaldurationprobability"] = Value.FromNumber(100 - double.Parse(probability, System.Globalization.CultureInfo.InvariantCulture));
            var output = Render("StarReport", Value.FromDictionary(body), "reportRotation");
            if (expected.Length == 0) Assert.AreEqual("", output);
            else
                Assert.Contains( expected + " rate of rotation", output);
        }

        [TestMethod]
        [DataRow("StarReport", "rotationalperiod", "reportRotation")]
        [DataRow("BodyReportSummary", "rotationalperiod", "reportRapidRotation")]
        [DataRow("BodyReportSummary", "orbitalperiod", "reportInterestingOrbits")]
        public void ZeroDurationDoesNotProduceAnEmptyPeriodDescription(string report, string property, string preference)
        {
            var body = BodyValues();
            body[ProbabilityName(property)] = 0;
            body[property] = 0;
            Assert.AreEqual("", Render(report, Value.FromDictionary(body), preference));
        }

        [TestMethod]
        public void DevelopmentDurationFormatterAndDiagnosticArePreserved()
        {
            var body = BodyValues();
            body["rotationaldurationprobability"] = 0;
            body["rotationalperiod"] = Value.FromNumber(1.0 / 24);
            Assert.Contains( "1 hour", Render("BodyReportSummary", Value.FromDictionary(body), "reportRapidRotation"));
            Assert.Contains( "{Round(reportbody.orbitalperiodprobability, 2)}", Template("BodyReportSummary"));
        }

        [TestMethod]
        [DataRow("WO", 0)]
        [DataRow("AEBE", 2)]
        [DataRow("WC", 2)]
        public void UnmigratedAgeReportsRetainTheirKnownTiedPopulationDefect(string stellarClass, int age)
        {
            var body = new Body { bodyname = "Test", systemname = "Test", stellarclass = stellarClass, age = age };
            var value = Value.FromReflection(body, BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
            Assert.Contains( "incredibly old age of " + (age * 1000000) + " years", Render("LegacyStarReport", value, "reportAge"));
            var migrated = Render("StarReport", value, "reportAge");
            Assert.DoesNotContain( "incredibly old", migrated );
            if (age == 0) Assert.DoesNotContain( "0 years", migrated );
        }

        [TestMethod]
        [DataRow("mass", 0, .4, "unusually low solar mass")]
        [DataRow("mass", 1, .6, "unusually low solar mass")]
        [DataRow("radius", 5, 4.6, "unusually low solar radius")]
        [DataRow("radius", 95, 95.4, "unusually high solar radius")]
        public void UnmigratedReportsCanChangeBranchesWhenDisplayRoundingIsRemoved(string property, double oldRounded, double unrounded, string expected)
        {
            var body = BodyValues();
            var preference = property == "mass" ? "reportMass" : "reportRadius";
            body[property + "probability"] = Value.FromNumber(oldRounded);
            Assert.AreEqual("", Render("LegacyStarReport", Value.FromDictionary(body), preference));
            body[property + "probability"] = Value.FromNumber(unrounded);
            Assert.Contains( expected, Render("LegacyStarReport", Value.FromDictionary(body), preference));
        }

        [TestMethod]
        public void MigratedZeroCheckFixDoesNotRewriteLegacyScripts()
        {
            var body = BodyValues();
            body["massprobability"] = 0;
            Assert.AreEqual("", Render("LegacyBodyReportSummary", Value.FromDictionary(body), "reportMass"));
            Assert.Contains( "incredibly low mass", Render("BodyReportSummary", Value.FromDictionary(body), "reportMass"));
        }

        [TestMethod]
        [DataRow("0.163897", "unusually elliptical", "")]
        [DataRow("0.192938", "extremely elliptical", "unusually elliptical")]
        [DataRow("0.223244", "incredibly elliptical", "extremely elliptical")]
        public void MigratedEccentricityIncludesQuantizedTiesAtSeverityBoundaries(string eccentricity, string expectedLegacy, string expectedMigrated)
        {
            var body = new Body { bodyname = "Test", systemname = "Test", planetClass = PlanetClass.MetalRichBody,
                eccentricity = decimal.Parse(eccentricity, System.Globalization.CultureInfo.InvariantCulture) };
            var value = Value.FromReflection(body, BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
            var legacy = Render("LegacyBodyReportSummary", value, "reportInterestingOrbits");
            var migrated = Render("BodyReportSummary", value, "reportInterestingOrbits");
            Assert.Contains( expectedLegacy, legacy);
            if (expectedMigrated.Length == 0) Assert.AreEqual("", migrated);
            else
                Assert.Contains( expectedMigrated, migrated);
        }
    }
}
