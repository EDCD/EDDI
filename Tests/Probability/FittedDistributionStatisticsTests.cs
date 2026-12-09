using EddiDataDefinitions;
using MathNet.Numerics;
using MathNet.Numerics.Distributions;
using MathNet.Numerics.Integration;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using System;
using System.Linq;
using Utilities;

namespace Tests.Probability
{
    [TestClass, TestCategory("UnitTests")]
    public class FittedDistributionStatisticsTests
    {
        [TestMethod]
        [System.Diagnostics.CodeAnalysis.SuppressMessage( "Performance", "CA1861:Avoid constant arrays as arguments", Justification = "Tests" )]
        public void StandardFamiliesKeepTheirKnownMeansAndMedians()
        {
            var lognormal = new FittedDistribution(FittedDistributionFamily.LogNormal, new[] { 1.0, .4 });
            Assert.AreEqual(Math.Exp(1.08), lognormal.Mean, 1e-12);
            Assert.AreEqual(Math.Exp(1), lognormal.Median, 1e-12);
            var weibull = new FittedDistribution(FittedDistributionFamily.Weibull, new[] { 2.0, 3.0 });
            Assert.AreEqual(3 * Math.Sqrt(Math.PI) / 2, weibull.Mean, 1e-12);
            Assert.AreEqual(3 * Math.Sqrt(Math.Log(2)), weibull.Median, 1e-12);
            var uniform = new FittedDistribution(FittedDistributionFamily.Uniform, Array.Empty<double>());
            Assert.AreEqual(180, uniform.Mean, 1e-12);
            Assert.AreEqual(180, uniform.Median, 1e-12);
            var student = new FittedDistribution(FittedDistributionFamily.StudentT, new[] { 4.0, 2.0, 2.0 });
            Assert.AreEqual(4, student.Mean, 1e-12);
            Assert.AreEqual(4, student.Median, 1e-12);
        }

        [TestMethod]
        [System.Diagnostics.CodeAnalysis.SuppressMessage( "Performance", "CA1861:Avoid constant arrays as arguments", Justification = "Tests" )]
        public void TruncationRenormalizesComponentWeightsAndChangesTheMean()
        {
            var positiveNormal = new FittedDistribution(FittedDistributionFamily.NormalStudentMixture, new[] { 1.0, 0, 2, 0, 1, .5 }, lower: 0);
            Assert.AreEqual(2 * Math.Sqrt(2 / Math.PI), positiveNormal.Mean, 1e-12);
            Assert.AreEqual(2 * Normal.InvCDF(0, 1, .75), positiveNormal.Median, 1e-10);
            var exponential = new FittedDistribution(FittedDistributionFamily.Weibull, new[] { 1.0, 2.0 }, lower: 3);
            Assert.AreEqual(5, exponential.Mean, 1e-11);
            Assert.AreEqual(3 + (2 * Math.Log(2)), exponential.Median, 1e-11);
            var lognormal = new FittedDistribution(FittedDistributionFamily.LogNormal, new[] { 0.0, 1.0 }, upper: 1);
            Assert.AreEqual(Math.Exp(.5) * Normal.CDF(0, 1, -1) / .5, lognormal.Mean, 1e-12);
            Assert.AreEqual(Math.Exp(Normal.InvCDF(0, 1, .25)), lognormal.Median, 1e-12);
        }

        [TestMethod]
        [System.Diagnostics.CodeAnalysis.SuppressMessage( "Performance", "CA1861:Avoid constant arrays as arguments", Justification = "Tests" )]
        public void BetaPopulationsAndAffineSupportPreserveAnalyticMeans()
        {
            var beta = new FittedDistribution(FittedDistributionFamily.BetaMixture, new[] { .25, 1, 1, 2, 1 });
            Assert.AreEqual((.25 * .5) + (.75 * 2 / 3), beta.Mean, 1e-12);
            var scaled = new FittedDistribution(FittedDistributionFamily.ScaledBeta, new[] { 2.0, 3.0 }, lower: 10, upper: 30);
            Assert.AreEqual(18, scaled.Mean, 1e-12);
            var three = new FittedDistribution(FittedDistributionFamily.ThreeScaledBetaMixture, new[] { .2, .3, 1, 1, 2, 1, 1, 2 }, lower: 10, upper: 30);
            Assert.AreEqual(10 + (20 * ((.2 / 2) + (.3 * 2 / 3) + (.5 / 3))), three.Mean, 1e-12);
            var core = new FittedDistribution(FittedDistributionFamily.CoreTwoBetaTail, new[] { .8, .25, 1, 1, 2, 1, 1, 1 }, lower: 0, upper: 1);
            Assert.AreEqual((.8 * .2 * ((.25 / 2) + (.75 * 2 / 3))) + (.2 * .6), core.Mean, 1e-12);
            var angular = new FittedDistribution(FittedDistributionFamily.NormalUniformMixture, new[] { .4, 0, 15 }, lower: -180, upper: 180);
            Assert.AreEqual(0, angular.Mean, 1e-12);
            Assert.AreEqual(0, angular.Median, 1e-12);
        }

        [TestMethod]
        public void DivergenceIsDistinguishedFromUndefinedAndRemovedByFiniteBounds()
        {
            var cauchy = new FittedDistribution(FittedDistributionFamily.StudentT, new[] { 0.0, 1, 1 });
            Assert.IsTrue(double.IsNaN(cauchy.Mean));
            Assert.AreEqual(0, cauchy.Median, 1e-12);
            Assert.IsTrue(double.IsPositiveInfinity(new FittedDistribution(FittedDistributionFamily.StudentT, new[] { 0.0, 1, .5 }, lower: 0).Mean));
            Assert.IsTrue(double.IsNegativeInfinity(new FittedDistribution(FittedDistributionFamily.StudentT, new[] { 0.0, 1, 1 }, upper: 0).Mean));
            var bounded = new FittedDistribution(FittedDistributionFamily.StudentT, new[] { 0.0, 1, 1 }, lower: -1, upper: 3);
            var angle = Math.Atan(3) - Math.Atan(-1);
            Assert.AreEqual(.5 * Math.Log(5) / angle, bounded.Mean, 1e-12);
            Assert.AreEqual(Math.Tan((Math.Atan(3) + Math.Atan(-1)) / 2), bounded.Median, 1e-12);
            var wideCauchy = new FittedDistribution(FittedDistributionFamily.StudentT, new[] { 0.0, 1, 1 }, lower: -1e200, upper: 1e200);
            Assert.AreEqual(0, wideCauchy.Mean, 1e-12);
            var logStudent = new FittedDistribution(FittedDistributionFamily.LogNormalStudentMixture, new[] { 0.0, 0, 1, 0, 1, 3 });
            Assert.IsTrue(double.IsPositiveInfinity(logStudent.Mean));
            var boundedLogStudent = new FittedDistribution(FittedDistributionFamily.LogNormalStudentMixture, new[] { 0.0, 0, 1, 0, 1, 3 }, upper: 2);
            var expected = GaussLegendreRule.Integrate(x => x <= 0 ? 0 : StudentT.PDF(0, 1, 3, Math.Log(x)), 0, 2, 512) / StudentT.CDF(0, 1, 3, Math.Log(2));
            Assert.AreEqual(expected, boundedLogStudent.Mean, 2e-7);
            var farTail = new FittedDistribution(FittedDistributionFamily.StudentT, new[] { 0.0, 1, .3 }, lower: 1e10);
            Assert.AreEqual(1e10 * Math.Pow(2, 1 / .3), farTail.Median, 1e10 * Math.Pow(2, 1 / .3) * 1e-7);
            Assert.AreEqual(.5, farTail.CumulativeDistribution(farTail.Median), 1e-10);
        }

        [TestMethod]
        [System.Diagnostics.CodeAnalysis.SuppressMessage( "Performance", "CA1861:Avoid constant arrays as arguments", Justification = "Tests" )]
        public void ObservedAtomsContributeTheirWeightsAndOwnAnExactMedian()
        {
            var atZero = new FittedDistribution(FittedDistributionFamily.Uniform, Array.Empty<double>(), atoms: new[] { 0.0 }, atomWeights: new[] { .6 });
            Assert.AreEqual(72, atZero.Mean, 1e-12);
            Assert.AreEqual(0, atZero.Median);

            var nonzero = new FittedDistribution(FittedDistributionFamily.BetaMixture, new[] { .5, 1, 1, 1, 1 }, atoms: new[] { .2 }, atomWeights: new[] { .6 });
            Assert.AreEqual(.32, nonzero.Mean, 1e-12);
            Assert.AreEqual(.2, nonzero.Median);

            var gap = new FittedDistribution(FittedDistributionFamily.BetaMixture, new[] { .5, 1, 1, 1, 1 }, atoms: new[] { 10.0 }, atomWeights: new[] { .5 });
            Assert.AreEqual(1, gap.Median, 1e-12);

            var cancellation = new FittedDistribution(FittedDistributionFamily.Uniform, Array.Empty<double>(), atoms: new[] { -1e20, 1e20 }, atomWeights: new[] { .25, .25 });
            Assert.AreEqual(90, cancellation.Mean, 1e-12);
        }

        [TestMethod]
        [System.Diagnostics.CodeAnalysis.SuppressMessage( "Performance", "CA1861:Avoid constant arrays as arguments", Justification = "Tests" )]
        public void RecordedStatisticsIncludeLatticeJumpsAndOffLatticeAtoms()
        {
            var uniform = new FittedDistribution(FittedDistributionFamily.BetaMixture, new[] { .5, 1, 1, 1, 1 }, recordingQuantum: .1);
            Assert.AreEqual(.5, uniform.Mean, 1e-12);
            Assert.AreEqual(.5, uniform.Median);

            var withAtoms = new FittedDistribution(FittedDistributionFamily.BetaMixture, new[] { .5, 1, 1, 1, 1 }, atoms: new[] { 0.0, .35, 1.0 }, atomWeights: new[] { .1, .6, .1 }, recordingQuantum: .1);
            Assert.AreEqual(.41, withAtoms.Mean, 1e-12);
            Assert.AreEqual(.35, withAtoms.Median);

            var veryFine = new FittedDistribution(FittedDistributionFamily.BetaMixture, new[] { .5, 1, 1, 1, 1 }, recordingQuantum: 1e-12);
            Assert.AreEqual(.5, veryFine.Mean, 1e-10);
            Assert.AreEqual(.5, veryFine.Median, 1e-12);
        }

        [TestMethod]
        [System.Diagnostics.CodeAnalysis.SuppressMessage( "Performance", "CA1861:Avoid constant arrays as arguments", Justification = "Tests" )]
        public void QuantileMeansIntegrateSegmentsAndDoNotTruncateDivergentLogTails()
        {
            var probabilities = new[] { .01 }.Concat(Enumerable.Range(1, 19).Select(i => i * .05)).Append(.99).ToArray();
            var linear = new FittedDistribution(FittedDistributionFamily.QuantileLinearCdf, probabilities);
            Assert.AreEqual(.5, linear.Mean, 1e-12);
            Assert.AreEqual(.5, linear.Median, 1e-12);
            var bounded = new FittedDistribution(FittedDistributionFamily.QuantileLinearCdf, probabilities, lower: .2, upper: .8);
            Assert.AreEqual(.5, bounded.Mean, 1e-12);
            Assert.AreEqual(.5, bounded.Median, 1e-12);
            var log = new FittedDistribution(FittedDistributionFamily.QuantileLinearCdf, probabilities, logCoordinates: true);
            var expected = (.01 * Math.Exp(.01) / 1.01) + Math.Exp(.99) - Math.Exp(.01) + (.01 * Math.Exp(.99) / .99);
            Assert.AreEqual(expected, log.Mean, 1e-12);
            Assert.AreEqual(Math.Exp(.5), log.Median, 1e-12);
            var wide = probabilities.Select(x => x * 200).ToArray();
            var divergent = new FittedDistribution(FittedDistributionFamily.QuantileLinearCdf, wide, logCoordinates: true);
            Assert.IsTrue(double.IsPositiveInfinity(divergent.Mean));
            Assert.AreEqual(Math.Exp(100), divergent.Median, Math.Exp(100) * 1e-12);
            var finite = new FittedDistribution(FittedDistributionFamily.QuantileLinearCdf, wide, upper: Math.Exp(190), logCoordinates: true);
            Assert.IsTrue(double.IsFinite(finite.Mean) && finite.Mean > 0 && finite.Mean < Math.Exp(190));
        }

        [TestMethod]
        public void InstalledModelsHaveValidMediansAndReportTheirActualTailMeans()
        {
            var undefined = new[] { "HighMetalContentBody/inclination", "IcyBody/inclination", "RockyIceBody/inclination", "WaterWorld/inclination" };
            var infinite = new[] { "SudarskyClassIGasGiant/orbitalperiod", "SudarskyClassIIGasGiant/orbitalperiod", "SudarskyClassIIIGasGiant/orbitalperiod", "EarthLikeBody/density", "HighMetalContentBody/temperature", "WaterGiant/orbitalperiod", "WaterGiant/temperature", "HighMetalContentBody/pressure" };
            foreach (var entry in PlanetDistributionTests.AcceptedModels())
            {
                var planet = (PlanetClass)typeof(PlanetClass).GetField((string)entry[0]).GetValue(null);
                var property = (string)entry[1] == "temperature" ? "tempdistribution" : entry[1] + "distribution";
                var distribution = (FittedDistribution)typeof(PlanetClass).GetProperty(property).GetValue(planet);
                var median = distribution.Median;
                Assert.IsTrue(double.IsFinite(median), $"{entry[0]}/{property}");
                Assert.IsGreaterThanOrEqualTo( .5 - 1e-12, distribution.CumulativeDistribution(median));
                Assert.IsLessThanOrEqualTo( .5 + 1e-12, distribution.CumulativeDistribution(Math.BitDecrement(median)));
                var key = entry[0] + "/" + entry[1];
                if (undefined.Contains(key)) Assert.IsTrue(double.IsNaN(distribution.Mean), key);
                else if (infinite.Contains(key)) Assert.IsTrue(double.IsPositiveInfinity(distribution.Mean), key);
                else Assert.IsTrue(double.IsFinite(distribution.Mean), key);
            }
            var recorded = PlanetClass.MetalRichBody.eccentricitydistribution;
            Assert.AreEqual(Math.Round(recorded.Median * 1e6), recorded.Median * 1e6, 1e-10);
        }

        [TestMethod]
        public void InstalledRecordedMeanMatchesTheWeightedProbabilityMassSum()
        {
            var distribution = PlanetClass.MetalRichBody.eccentricitydistribution;
            double expected = 0, previous = distribution.CumulativeDistribution(0);
            for (var k = 1; k < 1000000; k++)
            {
                var x = k / 1000000.0;
                var cdf = distribution.CumulativeDistribution(x);
                expected += x * (cdf - previous);
                previous = cdf;
            }
            Assert.AreEqual(expected, distribution.Mean, 1e-11);
        }

        [TestMethod]
        [System.Diagnostics.CodeAnalysis.SuppressMessage("Performance", "CA1861:Avoid constant arrays as arguments", Justification = "Tests")]
        public void PopulationMeansAndAsymmetricQuantileBoundsUseProbabilityMass()
        {
            var two = new FittedDistribution(FittedDistributionFamily.LogNormalMixture, new[] { .3, 0, .5, 2, .25 });
            Assert.AreEqual((.3 * Math.Exp(.125)) + (.7 * Math.Exp(2.03125)), two.Mean, 1e-12);
            var three = new FittedDistribution(FittedDistributionFamily.ThreeLogNormalMixture, new[] { .2, .3, 0, .5, 1, .5, 2, .5 });
            Assert.AreEqual((.2 * Math.Exp(.125)) + (.3 * Math.Exp(1.125)) + (.5 * Math.Exp(2.125)), three.Mean, 1e-12);
            var probabilities = new[] { .01 }.Concat(Enumerable.Range(1, 19).Select(i => i * .05)).Append(.99).ToArray();
            var cut = new FittedDistribution(FittedDistributionFamily.QuantileLinearCdf, probabilities, lower: 0, upper: .8);
            Assert.AreEqual((.31995 + (.0001 / Math.E)) / (.8 - (.01 / Math.E)), cut.Mean, 1e-12);
            var logCut = new FittedDistribution(FittedDistributionFamily.QuantileLinearCdf, probabilities, lower: Math.Exp(.2), upper: Math.Exp(.8), logCoordinates: true);
            Assert.AreEqual((Math.Exp(.8) - Math.Exp(.2)) / .6, logCut.Mean, 1e-12);
            var nearCauchy = new FittedDistribution(FittedDistributionFamily.StudentT, new[] { 0.0, 1, 1 + 1e-12 }, lower: 0, upper: 3);
            Assert.AreEqual(.5 * Math.Log(10) / Math.Atan(3), nearCauchy.Mean, 1e-10);
        }

        [TestMethod]
        [System.Diagnostics.CodeAnalysis.SuppressMessage( "Performance", "CA1861:Avoid constant arrays as arguments", Justification = "Tests" )]
        public void FiniteBoundsRemainEffectiveWhenUntruncatedMomentFormulasOverflow()
        {
            var unbounded = new FittedDistribution(FittedDistributionFamily.LogNormal, new[] { 0.0, 1e200 });
            Assert.IsTrue(double.IsPositiveInfinity(unbounded.Mean));
            var bounded = new FittedDistribution(FittedDistributionFamily.LogNormal, new[] { 0.0, 40.0 }, upper: 1);
            var expected = GaussLegendreRule.Integrate(x => x <= 0 ? 0 : Normal.PDF(0, 40, Math.Log(x)), 0, 1, 512) / .5;
            Assert.AreEqual(expected, bounded.Mean, 2e-7);
            var weibull = new FittedDistribution(FittedDistributionFamily.Weibull, new[] { .001, 1.0 }, upper: 1);
            Assert.IsTrue(double.IsFinite(weibull.Mean) && weibull.Mean > 0 && weibull.Mean < 1);
            var narrowWeibull = new FittedDistribution(FittedDistributionFamily.Weibull, new[] { 2.0, 1.0 }, upper: 1e-5);
            Assert.AreEqual(2e-5 / 3, narrowWeibull.Mean, 1e-12);
        }
    }
}
