using MathNet.Numerics.Distributions;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using System;
using Utilities;

namespace Tests.Probability
{
    [TestClass, TestCategory("UnitTests")]
    public class MixtureDistributionTests
    {
        [TestMethod]
        public void SeparatedPopulationsPreserveTheirProbabilities()
        {
            var mixture = new MixtureDistribution(0.75, new ContinuousUniform(0, 2), new ContinuousUniform(10, 14));
            Assert.AreEqual(0.375, mixture.CumulativeDistribution(1), 1e-12);
            Assert.AreEqual(0.75, mixture.CumulativeDistribution(5), 1e-12);
            Assert.AreEqual(0.875, mixture.CumulativeDistribution(12), 1e-12);
            Assert.AreEqual(3.75, mixture.Mean, 1e-12);
            // Includes both within-population variance and separation of their means.
            Assert.AreEqual(23.2708333333333, mixture.Variance, 1e-12);
            Assert.AreEqual(130.96875 / Math.Pow(23.270833333333333, 1.5), mixture.Skewness, 1e-12);
            Assert.AreEqual(4.0 / 3, mixture.Median, 1e-12);
        }

        [TestMethod]
        public void IdenticalComponentsPreserveTheOriginalDistribution()
        {
            var original = new LogNormal(1, 0.4);
            var mixture = new MixtureDistribution(0.2, original, original);
            Assert.AreEqual(original.Mean, mixture.Mean, 1e-12);
            Assert.AreEqual(original.Variance, mixture.Variance, 1e-12);
            Assert.AreEqual(original.Skewness, mixture.Skewness, 1e-12);
            Assert.AreEqual(original.Median, mixture.Median, 1e-12);
            Assert.AreEqual(original.CumulativeDistribution(3), mixture.CumulativeDistribution(3), 1e-12);
        }

        [TestMethod]
        public void MedianHandlesWidelySeparatedScales()
        {
            var mixture = new MixtureDistribution(0.75, new ContinuousUniform(0, 2), new ContinuousUniform(1e100, 2e100));
            Assert.AreEqual(4.0 / 3, mixture.Median, 1e-12);
        }

        [TestMethod]
        public void PositivePopulationsHaveBoundedMonotonePercentiles()
        {
            var mixture = new MixtureDistribution(0.7, new LogNormal(-1, 0.1), new LogNormal(3, 0.3));
            var previous = 0.0;
            foreach (var value in new[] { 0.0, 0.1, 0.4, 1, 10, 20, 100, double.MaxValue })
            {
                var percentile = mixture.CumulativeDistribution(value);
                Assert.IsTrue(double.IsFinite(percentile) && percentile >= previous && percentile <= 1);
                previous = percentile;
            }
            Assert.AreEqual(0, mixture.CumulativeDistribution(double.NegativeInfinity));
            Assert.AreEqual(1, mixture.CumulativeDistribution(double.PositiveInfinity));
            Assert.AreEqual(50.0, (double)Utilities.Probability.CumulativeP(mixture, (decimal)mixture.Median).Value, 1e-10);
        }

        [TestMethod]
        public void InvalidWeightsAndMissingPopulationsAreRejected()
        {
            var population = new Normal(0, 1);
            foreach (var weight in new[] { double.NaN, double.NegativeInfinity, -0.1, 0, 1, 1.1, double.PositiveInfinity })
            {
                Assert.ThrowsExactly<ArgumentOutOfRangeException>(() => new MixtureDistribution(weight, population, population));
            }
            Assert.ThrowsExactly<ArgumentNullException>(() => new MixtureDistribution(0.5, null, population));
            Assert.ThrowsExactly<ArgumentNullException>(() => new MixtureDistribution(0.5, population, null));
            Assert.ThrowsExactly<NotSupportedException>(() => _ = new MixtureDistribution(0.5, population, population).Entropy);
        }

        [TestMethod]
        public void PointMassUsesInclusiveCdfAndSafeLeftLimit()
        {
            var mixture = new MixtureDistribution(0.8, new DiscreteUniform(0, 0), new DiscreteUniform(2, 2));
            Assert.AreEqual(0, mixture.CumulativeDistribution(Math.BitDecrement(0.0)));
            Assert.AreEqual(0.8, mixture.CumulativeDistribution(0), 1e-12);
            Assert.AreEqual(0.8, mixture.CumulativeDistribution(Math.BitDecrement(2.0)), 1e-12);
            Assert.AreEqual(1, mixture.CumulativeDistribution(2));
            Assert.AreEqual(0, mixture.Median);
            Assert.AreEqual(0.4, mixture.Mean, 1e-12);
            Assert.AreEqual(0.64, mixture.Variance, 1e-12);
            Assert.AreEqual(1.5, mixture.Skewness, 1e-12);

            var gammaTail = new MixtureDistribution(0.8, new DiscreteUniform(0, 0), new Gamma(2, 1));
            Assert.AreEqual(0, gammaTail.CumulativeDistribution(Math.BitDecrement(0.0)));
            Assert.AreEqual(0.8, gammaTail.CumulativeDistribution(0), 1e-12);
        }
    }
}

