using Microsoft.VisualStudio.TestTools.UnitTesting;
using System;
using System.Globalization;
using Utilities;

namespace Tests
{
    [TestClass, TestCategory("UnitTests")]
    public class InclinationNormalizationTests
    {
        [TestMethod]
        [DataRow("359.600003", "-0.399997")]
        [DataRow("349.799987", "-10.200013")]
        [DataRow("535.499996", "175.499996")]
        [DataRow("-359.6", "0.4")]
        [DataRow("180", "180")]
        [DataRow("-180", "-180")]
        [DataRow("180.000001", "-179.999999")]
        [DataRow("-180.000001", "179.999999")]
        [DataRow("540", "180")]
        [DataRow("-540", "-180")]
        [DataRow("720", "0")]
        [DataRow("-720", "0")]
        [DataRow("-12.3456789", "-12.3456789")]
        [DataRow("3600000000359.6", "-0.4")]
        [DataRow("79228162514264337593543950335", "135")]
        [DataRow("-79228162514264337593543950335", "-135")]
        public void RemovesWholeTurnsWithoutLosingPrecision(string source, string expected)
        {
            var input = decimal.Parse(source, CultureInfo.InvariantCulture);
            var result = ConstantConverters.NormalizePlanetInclination(input);
            Assert.AreEqual(decimal.Parse(expected, CultureInfo.InvariantCulture), result);
            Assert.AreEqual(result, ConstantConverters.NormalizePlanetInclination(result));
        }

        [TestMethod]
        public void MissingInclinationRemainsMissing()
        {
            Assert.IsNull(ConstantConverters.NormalizePlanetInclination(null));
        }
    }
}
