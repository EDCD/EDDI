using MathNet.Numerics.Distributions;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using System.Globalization;
using Utilities;

namespace Tests.Probability
{
    [TestClass, TestCategory("UnitTests")]
    public class ProbabilityTests
    {
        [TestMethod]
        [DataRow("0", "0")]
        [DataRow("0.00001234", "0.001234")]
        [DataRow("0.00009999", "0.009999")]
        [DataRow("0.0001", "0.01")]
        [DataRow("0.00010001", "0.010001")]
        [DataRow("0.0001234", "0.01234")]
        [DataRow("0.00099", "0.099")]
        [DataRow("0.00099999", "0.099999")]
        [DataRow("0.001", "0.1")]
        [DataRow("0.00100001", "0.100001")]
        [DataRow("0.001234", "0.1234")]
        [DataRow("0.002", "0.2")]
        [DataRow("0.004", "0.4")]
        [DataRow("0.005", "0.5")]
        [DataRow("0.006", "0.6")]
        [DataRow("0.008", "0.8")]
        [DataRow("0.009", "0.9")]
        [DataRow("0.00999999", "0.999999")]
        [DataRow("0.01", "1")]
        [DataRow("0.01000001", "1.000001")]
        [DataRow("0.125", "12.5")]
        [DataRow("0.135", "13.5")]
        [DataRow("0.5", "50")]
        public void PercentagesDoNotDeliberatelyRoundEitherTail(string probabilityText, string expectedPercentText)
        {
            var probability = decimal.Parse(probabilityText, CultureInfo.InvariantCulture);
            var expectedPercent = decimal.Parse(expectedPercentText, CultureInfo.InvariantCulture);
            // The uniform CDF is the input itself, independent of any fitted model.
            var distribution = new ContinuousUniform(0, 1);
            AssertPercentage(expectedPercent, Utilities.Probability.CumulativeP(distribution, probability));
            AssertPercentage(100M - expectedPercent, Utilities.Probability.CumulativeP(distribution, 1M - probability));
        }

        [TestMethod]
        [DataRow("0.00001234", "0.001234")]
        [DataRow("0.0001234", "0.01234")]
        [DataRow("0.001234", "0.1234")]
        [DataRow("0.004", "0.4")]
        public void AbsolutePercentilesPreserveLowerTailPrecisionForBothSigns(string magnitudeText, string expectedPercentText)
        {
            var magnitude = decimal.Parse(magnitudeText, CultureInfo.InvariantCulture);
            var expectedPercent = decimal.Parse(expectedPercentText, CultureInfo.InvariantCulture);
            var distribution = new ContinuousUniform(0, 1);
            AssertPercentage(expectedPercent, Utilities.Probability.CumulativeAbsoluteP(distribution, magnitude));
            AssertPercentage(expectedPercent, Utilities.Probability.CumulativeAbsoluteP(distribution, -magnitude));
        }

        [TestMethod]
        public void PercentagesRemainStrictlyMonotoneAcrossFormerRoundingBoundaries()
        {
            var distribution = new ContinuousUniform(0, 1);
            foreach (var boundary in new[] { .0001M, .001M, .01M, .99M, .999M, .9999M })
            {
                const decimal epsilon = .00000001M;
                var below = Utilities.Probability.CumulativeP(distribution, boundary - epsilon);
                var at = Utilities.Probability.CumulativeP(distribution, boundary);
                var above = Utilities.Probability.CumulativeP(distribution, boundary + epsilon);
                Assert.IsTrue(below < at && at < above, $"Lost precision at {boundary}");
            }
        }

        [TestMethod]
        public void MissingInputsRemainNull()
        {
            var distribution = new ContinuousUniform(0, 1);
            Assert.IsNull(Utilities.Probability.CumulativeP(null, .004M));
            Assert.IsNull(Utilities.Probability.CumulativeP(distribution, null));
            Assert.IsNull(Utilities.Probability.CumulativeAbsoluteP(null, .004M));
            Assert.IsNull(Utilities.Probability.CumulativeAbsoluteP(distribution, null));
        }

        private static void AssertPercentage(decimal expected, decimal? actual)
        {
            Assert.IsNotNull(actual);
            // The models calculate in double precision; conversion must not add display rounding.
            Assert.AreEqual((double)expected, (double)actual.Value, 1e-12);
        }
        [TestMethod]
        public void ContinuousUpperTailAndSupportEndpointsRemainWellDefined()
        {
            var distribution = new ContinuousUniform(0, 10);
            Assert.AreEqual(80M, Utilities.Probability.UpperTailP(distribution, 2));
            Assert.AreEqual(100M, Utilities.Probability.UpperTailP(distribution, 0));
            Assert.AreEqual(0M, Utilities.Probability.UpperTailP(distribution, 10));
            Assert.AreEqual(100M, Utilities.Probability.UpperTailP(distribution, decimal.MinValue));
            Assert.AreEqual(0M, Utilities.Probability.UpperTailP(distribution, decimal.MaxValue));
            Assert.AreEqual(100M, Utilities.Probability.UpperTailP(new Gamma(2, 1), 0));
            Assert.AreEqual(100M, Utilities.Probability.UpperTailP(new DiscreteUniform(0, 0), 0));
            Assert.AreEqual(0M, Utilities.Probability.UpperTailP(new DiscreteUniform(0, 0), 1));
            Assert.IsNull(Utilities.Probability.UpperTailP(distribution, null));
            Assert.IsNull(Utilities.Probability.UpperTailP(null, 1));
        }

        [TestMethod]
        public void MixedAndFittedUpperEndpointsDoNotInventAnAdjacentValuePopulation()
        {
            var continuous = new ContinuousUniform(0, 1);
            var mixed = new MixtureDistribution(.8, new DiscreteUniform(0, 0), continuous);
            Assert.AreEqual(0M, Utilities.Probability.UpperTailP(mixed, 1));
            var atoms = new[] { 1.0 };
            var atomWeights = new[] { .8 };
            var fitted = new FittedDistribution(FittedDistributionFamily.Uniform, [], lower: 0, upper: 1,
                atoms: atoms, atomWeights: atomWeights);
            Assert.AreEqual(80M, Utilities.Probability.UpperTailP(fitted, 1));
            Assert.AreEqual(100M, Utilities.Probability.CumulativeP(fitted, 1));
            Assert.AreEqual(20M, Utilities.Probability.CumulativeP(fitted, 0.999999999999999M));
        }

        [TestMethod]
        public void UpperTailPreservesPrecisionBeforeAndAfterComplementing()
        {
            var distribution = new ContinuousUniform(0, 1);
            Assert.AreEqual(.001234, (double)Utilities.Probability.UpperTailP(distribution, .99998766M).Value, 1e-12);
            Assert.AreEqual(.01234, (double)Utilities.Probability.UpperTailP(distribution, .9998766M).Value, 1e-12);
            Assert.AreEqual(.1234, (double)Utilities.Probability.UpperTailP(distribution, .998766M).Value, 1e-12);
            Assert.IsGreaterThan( 0, Utilities.Probability.UpperTailP(distribution, .99999999999M) ?? 0);
        }

        [TestMethod]
        public void FoldedDurationIncludesBothSignedEndpointPopulations()
        {
            var endpoints = new MixtureDistribution(.4, new DiscreteUniform(-2, -2), new DiscreteUniform(2, 2));
            var distribution = new MixtureDistribution(.3, new DiscreteUniform(0, 0), endpoints);
            Assert.AreEqual(30M, Utilities.Probability.CumulativeAbsoluteP(distribution, 0));
            foreach (var value in new[] { -1M, 1M })
                Assert.AreEqual(30M, Utilities.Probability.CumulativeAbsoluteP(distribution, value));
            foreach (var value in new[] { -2M, 2M })
                Assert.AreEqual(100M, Utilities.Probability.CumulativeAbsoluteP(distribution, value));
            Assert.AreEqual(100M, Utilities.Probability.CumulativeAbsoluteP(distribution, decimal.MaxValue));
            Assert.AreEqual(68.2689492137086, (double)Utilities.Probability.CumulativeAbsoluteP(new Normal(0, 1), 1).Value, 1e-11);
            Assert.AreEqual(68.2689492137086, (double)Utilities.Probability.CumulativeAbsoluteP(new Normal(0, 1), -1).Value, 1e-11);
            Assert.AreEqual(0M, Utilities.Probability.CumulativeAbsoluteP(new Normal(0, 1), 0));
            Assert.AreEqual(100M, Utilities.Probability.CumulativeAbsoluteP(new Normal(0, 1), decimal.MaxValue));
            Assert.AreEqual(0M, Utilities.Probability.CumulativeAbsoluteP(new Gamma(2, 1), 0));
            Assert.AreEqual(Utilities.Probability.CumulativeP(new Gamma(2, 1), 1), Utilities.Probability.CumulativeAbsoluteP(new Gamma(2, 1), -1));
        }
    }
}
