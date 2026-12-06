using EddiDataDefinitions;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using System;
using Utilities;

namespace Tests
{
    [TestClass, TestCategory("UnitTests")]
    public class StarDistributionTests
    {
        [TestMethod]
        public void RedGiantRadiusPreservesTheSmallAndLargePopulations()
        {
            // Pooled Spansh bin counts: 241212/408724 below exp(-0.7),
            // and 302168/408724 below the gap between dwarf-like and giant radii.
            var distribution = StarClass.M_RedGiant.radiusdistribution;
            Assert.AreEqual(0.5901586400602852, distribution.CumulativeDistribution(Math.Exp(-0.7)), 0.01);
            Assert.AreEqual(0.7393155283271842, distribution.CumulativeDistribution(3), 0.01);
            Assert.AreEqual(0.9700825006605924, distribution.CumulativeDistribution(Math.Exp(3.5)), 0.01);
        }

        [TestMethod]
        public void BlueWhiteSupergiantRadiusPreservesItsDominantPopulation()
        {
            var distribution = StarClass.A_BlueWhiteSuperGiant.radiusdistribution;
            Assert.AreEqual(0.7308242329693188, distribution.CumulativeDistribution(Math.Exp(3.9)), 0.03);
            Assert.AreEqual(0.8636245449817993, distribution.CumulativeDistribution(Math.Exp(4.0)), 0.03);
        }

        [TestMethod]
        public void YoungestAgeBucketPreservesItsObservedWeight()
        {
            var distribution = StarClass.B_BlueWhiteSuperGiant.agedistribution;
            Assert.AreEqual(0.8430892317740224, distribution.CumulativeDistribution(Math.Exp(0.1)), 0.02);
            Assert.IsTrue(double.IsFinite(distribution.CumulativeDistribution(0)));
            // Probability's decimal conversion must remain safe at both ends of the input domain.
            Assert.IsNotNull(Probability.CumulativeP(distribution, 0));
            Assert.IsNotNull(Probability.CumulativeP(distribution, decimal.MaxValue));
        }

        [TestMethod]
        [DataRow("WC", 20634L, 21000L, 98.0)]
        [DataRow("WN", 14710L, 14798L, 99.41)]
        [DataRow("WNC", 14574L, 14644L, 99.52)]
        [DataRow("WO", 46092L, 46092L, 100.0)]
        [DataRow("O", 202274L, 292420L, 69.0)]
        [DataRow("TTS", 74946L, 5871950L, 1.0)]
        public void ZeroAgePercentileIncludesTheObservedZeroMass(string stellarClass, long zeroCount, long totalCount, double expectedPercent)
        {
            var body = new Body { stellarclass = stellarClass, age = 0 };
            var distribution = body.starClass.agedistribution;
            Assert.AreEqual((double)zeroCount / totalCount, distribution.CumulativeDistribution(0), 1e-11);
            Assert.AreEqual(0, distribution.CumulativeDistribution(Math.BitDecrement(0.0)));
            Assert.AreEqual((decimal)expectedPercent, body.ageprobability);
        }

        [TestMethod]
        public void TwoObservedIntegerAgesKeepTheirInclusiveSteps()
        {
            var distribution = StarClass.WC.agedistribution;
            Assert.AreEqual(20634.0 / 21000, distribution.CumulativeDistribution(1), 1e-11);
            Assert.AreEqual(20634.0 / 21000, distribution.CumulativeDistribution(Math.BitDecrement(2.0)), 1e-11);
            Assert.AreEqual(1, distribution.CumulativeDistribution(2));
            var body = new Body { stellarclass = "WC", age = 2 };
            Assert.AreEqual(100M, body.ageprobability);
            body.age = null;
            Assert.IsNull(body.ageprobability);
        }

        [TestMethod]
        public void TTauriAgePreservesTheMeasuredYoungAtomAndBroadTail()
        {
            var distribution = StarClass.TTS.agedistribution;
            // Original pooled counts, not fitted parameters: zero plus age two owns 777350/5871950.
            Assert.AreEqual(74946.0 / 5871950, distribution.CumulativeDistribution(Math.BitDecrement(2.0)), 1e-11);
            Assert.AreEqual(777350.0 / 5871950, distribution.CumulativeDistribution(2), 1e-11);
            Assert.AreEqual(2969966.0 / 5871950, distribution.CumulativeDistribution(Math.Exp(4.4)), 0.045);
            Assert.AreEqual(5699418.0 / 5871950, distribution.CumulativeDistribution(Math.Exp(5.3)), 0.045);
        }

        [TestMethod]
        public void RedGiantAgeCapturesTheBoundedOlderPopulation()
        {
            var distribution = StarClass.M_RedGiant.agedistribution;
            Assert.AreEqual(0, distribution.CumulativeDistribution(0));
            Assert.AreEqual(1, distribution.CumulativeDistribution(Math.Exp(9.5)), 1e-10);
            // Pooled histogram CDFs at representative original-bin boundaries.
            Assert.AreEqual(0.42943404351102454, distribution.CumulativeDistribution(Math.Exp(8.8)), 0.04);
            Assert.AreEqual(0.7198892161947916, distribution.CumulativeDistribution(Math.Exp(9.3)), 0.04);
        }

        [TestMethod]
        [DataRow("G_WhiteSuperGiant", "radiusdistribution", 37)]
        [DataRow("CN", "massdistribution", -1)]
        [DataRow("CJ", "massdistribution", -1)]
        [DataRow("CN", "radiusdistribution", 33)]
        [DataRow("CJ", "radiusdistribution", 33)]
        [DataRow("CN", "agedistribution", 94)]
        [DataRow("CJ", "agedistribution", 94)]
        [DataRow("WO", "agedistribution", 0)]
        public void SingleBinPropertiesRespectTheirKnownBounds(string stellarClass, string property, int bin)
        {
            var distribution = (MathNet.Numerics.Distributions.IUnivariateDistribution)
                typeof(StarClass).GetProperty(property).GetValue(StarClass.FromEDName(stellarClass));
            var lower = property == "agedistribution" && bin == 0 ? 0 : Math.Exp(bin / 10.0);
            var upper = Math.Exp((bin + 1) / 10.0);
            Assert.AreEqual(0, distribution.CumulativeDistribution(Math.BitDecrement(lower)), 1e-9);
            Assert.AreEqual(1, distribution.CumulativeDistribution(upper), 1e-9);
            Assert.IsTrue(distribution.Mean >= lower && distribution.Mean <= upper);
        }
    }
}
