using EddiDataDefinitions;
using MathNet.Numerics.Distributions;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using Utilities;

namespace Tests.Probability
{
    [TestClass, TestCategory("UnitTests")]
    public class PlanetDistributionTests
    {
        public static IEnumerable<object[]> AcceptedModels()
        {
            using var stream = typeof(PlanetDistributionTests).Assembly.GetManifestResourceStream("Tests.PlanetDistributionCdf.csv");
            using var reader = new StreamReader(stream);
            reader.ReadLine();
            var rows = new List<string[]>();
            while (reader.ReadLine() is { } line) rows.Add(line.Split(','));
            foreach (var group in rows.GroupBy(r => (Field: r[0], Property: r[1])))
                yield return new object[] { group.Key.Field, group.Key.Property,
                    group.Select(r => double.Parse(r[2], CultureInfo.InvariantCulture)).ToArray(),
                    group.Select(r => double.Parse(r[3], CultureInfo.InvariantCulture)).ToArray() };
        }

        [TestMethod, DynamicData(nameof(AcceptedModels))]
        public void AcceptedModelMatchesIndependentReviewedCdf(string field, string property, double[] values, double[] expected)
        {
            var planetClass = (PlanetClass)typeof(PlanetClass).GetField(field).GetValue(null);
            var name = property == "temperature" ? "tempdistribution" : property + "distribution";
            var distribution = (IUnivariateDistribution)typeof(PlanetClass).GetProperty(name).GetValue(planetClass);
            Assert.IsInstanceOfType<FittedDistribution>(distribution);
            for (var i = 0; i < values.Length; i++)
                Assert.AreEqual(expected[i], distribution.CumulativeDistribution(values[i]), 1e-9,
                    $"{field}/{property} at {values[i]:R}");
            Assert.AreEqual(0, distribution.CumulativeDistribution(double.NegativeInfinity));
            Assert.AreEqual(1, distribution.CumulativeDistribution(double.PositiveInfinity));
            var previous = 0.0;
            foreach (var value in values.Order())
            {
                var p = distribution.CumulativeDistribution(value);
                Assert.IsTrue(double.IsFinite(p) && p >= previous && p <= 1);
                previous = p;
            }
            Assert.IsNotNull(Utilities.Probability.CumulativeP(distribution, decimal.MinValue));
            Assert.IsNotNull(Utilities.Probability.CumulativeP(distribution, decimal.MaxValue));
        }

        [TestMethod]
        public void RefinedClassVEccentricityIncludesBothObservedPointMasses()
        {
            var distribution = PlanetClass.SudarskyClassVGasGiant.eccentricitydistribution;
            Assert.AreEqual(1179.0 / 14887, distribution.CumulativeDistribution(0), 1e-12);
            Assert.AreEqual(0, distribution.CumulativeDistribution(Math.BitDecrement(0.0)));
            Assert.AreEqual(1156.0 / 14887, distribution.CumulativeDistribution(.01)
                - distribution.CumulativeDistribution(Math.BitDecrement(.01)), 1e-12);
            Assert.AreEqual(0, distribution.CumulativeDistribution(-.01));
            Assert.AreEqual(1, distribution.CumulativeDistribution(1));
            // Observed monthly CDFs, independent of the fitted parameters.
            Assert.AreEqual(.5, distribution.CumulativeDistribution(.028361), .02);
            Assert.AreEqual(.9, distribution.CumulativeDistribution(.199579), .02);
            var body = new Body { planetClass = PlanetClass.SudarskyClassVGasGiant, eccentricity = .01M };
            Assert.AreEqual(Utilities.Probability.CumulativeP(distribution, .01M), body.eccentricityprobability);
            Assert.AreEqual(.01M, body.eccentricity);
            body.eccentricity = null;
            Assert.IsNull(body.eccentricityprobability);
        }

        [TestMethod]
        public void MetalRichRecordedValueCdfKeepsTrueLeftLimitsWithoutRoundingTheBody()
        {
            var distribution = PlanetClass.MetalRichBody.eccentricitydistribution;
            Assert.AreEqual(2335.0 / 23607, distribution.CumulativeDistribution(0), 1e-12);
            Assert.AreEqual(distribution.CumulativeDistribution(0), distribution.CumulativeDistribution(Math.BitDecrement(1e-6)), 1e-12);
            Assert.IsGreaterThan(distribution.CumulativeDistribution(0), distribution.CumulativeDistribution(1e-6));
            Assert.AreEqual(distribution.CumulativeDistribution(1e-6), distribution.CumulativeDistribution(1.999999e-6), 1e-12);
            var body = new Body { planetClass = PlanetClass.MetalRichBody, eccentricity = .000001999999M };
            Assert.AreEqual(Utilities.Probability.CumulativeP(distribution, body.eccentricity), body.eccentricityprobability);
            Assert.AreEqual(.000001999999M, body.eccentricity);
        }

        [TestMethod]
        public void AcceptedDurationModelsUseMagnitudesAndPreserveBodyDirection()
        {
            foreach (var field in typeof(PlanetClass).GetFields().Where(f => f.FieldType == typeof(PlanetClass)))
            {
                var planetClass = (PlanetClass)field.GetValue(null);
                var body = new Body { planetClass = planetClass, orbitalperiod = 123, rotationalperiod = 2 };
                var orbit = body.orbitaldurationprobability;
                var rotation = body.rotationaldurationprobability;
                body.orbitalperiod = -123;
                body.rotationalperiod = -2;
                Assert.AreEqual(orbit, body.orbitaldurationprobability, field.Name);
                Assert.AreEqual(rotation, body.rotationaldurationprobability, field.Name);
                Assert.AreEqual(-123M, body.orbitalperiod);
                Assert.AreEqual(-2M, body.rotationalperiod);
            }
        }

        [TestMethod]
        public void RareAndAbsentClassesKeepTheirReviewedFallbacks()
        {
            Assert.IsInstanceOfType<Normal>(PlanetClass.HeliumGasGiant.massdistribution);
            Assert.IsNull(PlanetClass.WaterGiantWithLife.massdistribution);
            Assert.IsNull(PlanetClass.None.massdistribution);
            Assert.IsNull(PlanetClass.SudarskyClassVGasGiant.pressuredistribution);
            Assert.AreEqual(213, AcceptedModels().Count());
        }

        [TestMethod]
        public void InvalidCalibrationsFailAtConstruction()
        {
            var logNormalParameters = new[] { 0.0, 0.0 };
            var logNormalMixtureParameters = new[] { 1.1, 0, 1, 0, 1 };
            var normalUniformMixtureParameters = new[] { .5, 0, 1 };
            var logNormalOORParameters = new[] { 0.0, 1.0 };
            var logNormalLowerParameter = new[] { 0.0 };
            var logNormalHigherParameter = new[] { 1.0 };

            Assert.ThrowsExactly<ArgumentException>(() => new FittedDistribution(FittedDistributionFamily.LogNormal, logNormalParameters ) );
            Assert.ThrowsExactly<ArgumentException>(() => new FittedDistribution(FittedDistributionFamily.LogNormalMixture, logNormalMixtureParameters ) );
            Assert.ThrowsExactly<ArgumentException>(() => new FittedDistribution(FittedDistributionFamily.NormalUniformMixture, normalUniformMixtureParameters ) );
            Assert.ThrowsExactly<ArgumentException>(() => new FittedDistribution(FittedDistributionFamily.LogNormal, logNormalOORParameters, atoms: logNormalLowerParameter, atomWeights: logNormalHigherParameter ) );
            Assert.ThrowsExactly<ArgumentException>(() => new FittedDistribution(FittedDistributionFamily.QuantileLinearCdf, new double[21]));
            Assert.ThrowsExactly<ArgumentOutOfRangeException>(() => new FittedDistribution(FittedDistributionFamily.LogNormal, logNormalOORParameters, recordingQuantum: double.NaN));
        }
        [TestMethod]
        [DataRow("Rocky Ice world")]
        [DataRow("ROCKY ICE WORLD")]
        [DataRow("rocky ice world")]
        public void SpanshRockyIceNamesResolveWithoutRewritingTheResourceName(string name)
        {
            Assert.AreSame(PlanetClass.RockyIceBody, PlanetClass.FromName(name));
        }
    }
}
