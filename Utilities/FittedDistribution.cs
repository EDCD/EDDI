using MathNet.Numerics.Distributions;
using System;
using System.Linq;

namespace Utilities
{
    public enum FittedDistributionFamily
    {
        LogNormal, LogNormalMixture, ThreeLogNormalMixture, Weibull, StudentT,
        NormalStudentMixture, LogNormalStudentMixture, BetaMixture, ScaledBeta,
        ThreeScaledBetaMixture, CoreTwoBetaTail, NormalUniformMixture, QuantileLinearCdf, Uniform
    }

    /// <summary>
    /// A calibrated percentile CDF, including observed atoms and optional recorded-value steps.
    /// Parameters and derived means/medians use the consumer's units. Sampling is not implemented.
    /// </summary>
    public sealed partial class FittedDistribution : IUnivariateDistribution
    {
        private static readonly double[] Probabilities = new[] { .01 }
            .Concat(Enumerable.Range(1, 19).Select(i => i * .05)).Concat(new[] { .99 }).ToArray();
        private readonly FittedDistributionFamily family;
        private readonly double[] p;
        private readonly double? lower;
        private readonly double? upper;
        private readonly bool logCoordinates;
        private readonly double[] atoms;
        private readonly double[] atomWeights;
        private readonly double continuousWeight;
        private readonly long recordingSteps;
        private readonly double latentLow;
        private readonly double latentMass;
        private readonly double recordedLow;
        private readonly double recordedMass;
        private readonly Lazy<double> mean;
        private readonly Lazy<double> median;

        public FittedDistribution(FittedDistributionFamily family, double[] parameters,
            double? lower = null, double? upper = null, bool logCoordinates = false,
            double[] atoms = null, double[] atomWeights = null, double recordingQuantum = 0)
        {
            var count = family switch
            {
                FittedDistributionFamily.Uniform => 0,
                FittedDistributionFamily.LogNormal or FittedDistributionFamily.Weibull or FittedDistributionFamily.ScaledBeta => 2,
                FittedDistributionFamily.StudentT or FittedDistributionFamily.NormalUniformMixture => 3,
                FittedDistributionFamily.LogNormalMixture or FittedDistributionFamily.NormalStudentMixture or FittedDistributionFamily.BetaMixture => family == FittedDistributionFamily.NormalStudentMixture ? 6 : 5,
                FittedDistributionFamily.LogNormalStudentMixture => 6,
                FittedDistributionFamily.ThreeLogNormalMixture or FittedDistributionFamily.ThreeScaledBetaMixture or FittedDistributionFamily.CoreTwoBetaTail => 8,
                FittedDistributionFamily.QuantileLinearCdf => 21,
                _ => throw new ArgumentOutOfRangeException(nameof(family))
            };
            if (parameters == null || parameters.Length != count || parameters.Any(x => !double.IsFinite(x)))
                throw new ArgumentException("Invalid fitted parameters.", nameof(parameters));
            if ((lower.HasValue && !double.IsFinite(lower.Value)) || (upper.HasValue && !double.IsFinite(upper.Value)) || lower >= upper)
                throw new ArgumentException("Invalid fitted support.");
            if ((atoms == null) != (atomWeights == null) || atoms?.Length != atomWeights?.Length
                || atoms?.Any(x => !double.IsFinite(x)) == true
                || atomWeights?.Any(x => !double.IsFinite(x) || x < 0) == true
                || atomWeights?.Sum() >= 1)
                throw new ArgumentException("Invalid atom weights.");
            if (!double.IsFinite(recordingQuantum) || recordingQuantum < 0
                || (recordingQuantum > 0 && (recordingQuantum >= .5 || Math.Abs((1 / recordingQuantum) - Math.Round(1 / recordingQuantum)) > 1e-7)))
                throw new ArgumentOutOfRangeException(nameof(recordingQuantum));

            this.family = family;
            p = (double[])parameters.Clone();
            this.lower = lower;
            this.upper = upper;
            this.logCoordinates = logCoordinates;
            this.atoms = atoms == null ? Array.Empty<double>() : (double[])atoms.Clone();
            this.atomWeights = atomWeights == null ? Array.Empty<double>() : (double[])atomWeights.Clone();
            continuousWeight = 1 - this.atomWeights.Sum();
            recordingSteps = recordingQuantum == 0 ? 0 : checked((long)Math.Round(1 / recordingQuantum));
            if (family == FittedDistributionFamily.QuantileLinearCdf && p.Zip(p.Skip(1), (a, b) => b > a).Any(increasing => !increasing))
                throw new ArgumentException("Quantile knots must increase.", nameof(parameters));
            if ((family is FittedDistributionFamily.ScaledBeta or FittedDistributionFamily.ThreeScaledBetaMixture or FittedDistributionFamily.NormalUniformMixture) && (!lower.HasValue || !upper.HasValue))
                throw new ArgumentException("This model requires both bounds.");
            ValidateParameters();
            latentLow = lower.HasValue ? Raw(lower.Value) : 0;
            latentMass = (upper.HasValue ? Raw(upper.Value) : 1) - latentLow;
            if (!double.IsFinite(latentMass) || latentMass <= 0) throw new ArgumentException("Empty fitted support.");
            recordedLow = recordingSteps == 0 ? 0 : Latent(.5 / recordingSteps);
            recordedMass = recordingSteps == 0 ? 1 : Latent(1 - (.5 / recordingSteps)) - recordedLow;
            if (!double.IsFinite(recordedMass) || recordedMass <= 0) throw new ArgumentException("Empty recorded support.");
            mean = new Lazy<double>(CalculateMean);
            median = new Lazy<double>(CalculateMedian);
        }

        private void ValidateParameters()
        {
            var positive = family switch
            {
                FittedDistributionFamily.LogNormal => new[] { 1 },
                FittedDistributionFamily.Weibull or FittedDistributionFamily.ScaledBeta => new[] { 0, 1 },
                FittedDistributionFamily.StudentT => new[] { 1, 2 },
                FittedDistributionFamily.LogNormalMixture => new[] { 2, 4 },
                FittedDistributionFamily.ThreeLogNormalMixture => new[] { 3, 5, 7 },
                FittedDistributionFamily.NormalStudentMixture or FittedDistributionFamily.LogNormalStudentMixture => new[] { 2, 4, 5 },
                FittedDistributionFamily.BetaMixture => new[] { 1, 2, 3, 4 },
                FittedDistributionFamily.ThreeScaledBetaMixture or FittedDistributionFamily.CoreTwoBetaTail => new[] { 2, 3, 4, 5, 6, 7 },
                FittedDistributionFamily.NormalUniformMixture => new[] { 2 },
                _ => Array.Empty<int>()
            };
            if (positive.Any(i => p[i] <= 0)) throw new ArgumentException("Scales and shapes must be positive.");
            var mixture = family is FittedDistributionFamily.LogNormalMixture or FittedDistributionFamily.ThreeLogNormalMixture
                or FittedDistributionFamily.NormalStudentMixture or FittedDistributionFamily.LogNormalStudentMixture
                or FittedDistributionFamily.BetaMixture or FittedDistributionFamily.ThreeScaledBetaMixture
                or FittedDistributionFamily.CoreTwoBetaTail or FittedDistributionFamily.NormalUniformMixture;
            if (mixture && (p[0] < 0 || p[0] > 1)) throw new ArgumentException("Invalid mixture weight.");
            if (family == FittedDistributionFamily.CoreTwoBetaTail && (p[1] < 0 || p[1] > 1))
                throw new ArgumentException("Invalid core mixture weight.");
            if ((family is FittedDistributionFamily.ThreeLogNormalMixture or FittedDistributionFamily.ThreeScaledBetaMixture)
                && (p[1] < 0 || p[0] + p[1] > 1)) throw new ArgumentException("Invalid mixture weights.");
        }

        public double CumulativeDistribution(double x)
        {
            if (double.IsNaN(x)) return double.NaN;
            if (double.IsNegativeInfinity(x)) return 0;
            if (double.IsPositiveInfinity(x)) return 1;
            var probability = continuousWeight * Conditional(x);
            for (var i = 0; i < atoms.Length; i++) if (x >= atoms[i]) probability += atomWeights[i];
            return Math.Clamp(probability, 0, 1);
        }

        internal double CumulativeDistributionBefore(double x)
        {
            if (double.IsNaN(x)) return double.NaN;
            if (double.IsNegativeInfinity(x)) return 0;
            if (double.IsPositiveInfinity(x)) return 1;
            var probability = continuousWeight * Conditional(recordingSteps == 0 ? x : Math.BitDecrement(x));
            for (var i = 0; i < atoms.Length; i++) if (x > atoms[i]) probability += atomWeights[i];
            return Math.Clamp(probability, 0, 1);
        }

        private double Conditional(double x)
        {
            if (recordingSteps == 0) return Latent(x);
            if (x <= 0) return 0;
            if (x >= 1) return 1;
            var k = (long)Math.Floor(x * recordingSteps);
            // Compare canonical reported values, so a true left limit stays below the step.
            // Tolerance-based snapping would incorrectly include an adjacent atom.
            if (x >= (k + 1) / (double)recordingSteps) k++;
            if (x < k / (double)recordingSteps) k--;
            if (k < 1) return 0;
            if (k >= recordingSteps - 1) return 1;
            return Math.Clamp((Latent((k + .5) / recordingSteps) - recordedLow) / recordedMass, 0, 1);
        }

        private double Latent(double x)
        {
            if (x <= lower) return 0;
            if (x >= upper) return 1;
            return Math.Clamp((Raw(x) - latentLow) / latentMass, 0, 1);
        }

        private double Raw(double x)
        {
            double B(int i, double y) => y <= 0 ? 0 : y >= 1 ? 1 : Beta.CDF(p[i], p[i + 1], y);
            double L(int i) => x <= 0 ? 0 : LogNormal.CDF(p[i], p[i + 1], x);
            var y = family is FittedDistributionFamily.ScaledBeta or FittedDistributionFamily.ThreeScaledBetaMixture
                ? (x - lower.Value) / (upper.Value - lower.Value) : x;
            return family switch
            {
                FittedDistributionFamily.LogNormal => L(0),
                FittedDistributionFamily.LogNormalMixture => (p[0] * L(1)) + ((1 - p[0]) * L(3)),
                FittedDistributionFamily.ThreeLogNormalMixture => (p[0] * L(2)) + (p[1] * L(4)) + ((1 - p[0] - p[1]) * L(6)),
                FittedDistributionFamily.Weibull => x <= 0 ? 0 : Weibull.CDF(p[0], p[1], x),
                FittedDistributionFamily.StudentT => StudentT.CDF(p[0], p[1], p[2], x),
                FittedDistributionFamily.NormalStudentMixture => (p[0] * Normal.CDF(p[1], p[2], x)) + ((1 - p[0]) * StudentT.CDF(p[3], p[4], p[5], x)),
                FittedDistributionFamily.LogNormalStudentMixture => x <= 0 ? 0 : (p[0] * Normal.CDF(p[1], p[2], Math.Log(x))) + ((1 - p[0]) * StudentT.CDF(p[3], p[4], p[5], Math.Log(x))),
                FittedDistributionFamily.BetaMixture => (p[0] * B(1, y)) + ((1 - p[0]) * B(3, y)),
                FittedDistributionFamily.ScaledBeta => B(0, y),
                FittedDistributionFamily.ThreeScaledBetaMixture => (p[0] * B(2, y)) + (p[1] * B(4, y)) + ((1 - p[0] - p[1]) * B(6, y)),
                FittedDistributionFamily.CoreTwoBetaTail => x <= .2 ? p[0] * ((p[1] * B(2, x / .2)) + ((1 - p[1]) * B(4, x / .2))) : p[0] + ((1 - p[0]) * B(6, (x - .2) / .8)),
                FittedDistributionFamily.NormalUniformMixture => (p[0] * (Normal.CDF(p[1], p[2], x) - Normal.CDF(p[1], p[2], lower.Value)) / (Normal.CDF(p[1], p[2], upper.Value) - Normal.CDF(p[1], p[2], lower.Value))) + ((1 - p[0]) * (x - lower.Value) / (upper.Value - lower.Value)),
                FittedDistributionFamily.QuantileLinearCdf => Quantile(x),
                FittedDistributionFamily.Uniform => x <= 0 ? 0 : x >= 360 ? 1 : x / 360,
                _ => throw new InvalidOperationException()
            };
        }

        private double Quantile(double x)
        {
            if (logCoordinates && x <= 0) return 0;
            var z = logCoordinates ? Math.Log(x) : x;
            if (z <= p[0]) return Probabilities[0] * Math.Exp((z - p[0]) / Math.Max(1e-12, Probabilities[0] * (p[1] - p[0]) / (Probabilities[1] - Probabilities[0])));
            if (z >= p[^1]) return 1 - ((1 - Probabilities[^1]) * Math.Exp(-(z - p[^1]) / Math.Max(1e-12, (1 - Probabilities[^1]) * (p[^1] - p[^2]) / (Probabilities[^1] - Probabilities[^2]))));
            var i = Array.BinarySearch(p, z);
            if (i >= 0) return Probabilities[i];
            i = ~i;
            return Probabilities[i - 1] + ((Probabilities[i] - Probabilities[i - 1]) * (z - p[i - 1]) / (p[i] - p[i - 1]));
        }

        /// <summary>Model expectation; NaN if undefined, or signed infinity for a divergent one-sided mean.</summary>
        public double Mean => mean.Value;
        /// <summary>Lower median: the smallest value whose inclusive CDF reaches one half.</summary>
        public double Median => median.Value;
        public double Variance => throw new NotSupportedException("Variance is not implemented for fitted distributions.");
        public double StdDev => throw new NotSupportedException("Variance is not implemented for fitted distributions.");
        public double Skewness => throw new NotSupportedException("Skewness is not implemented for fitted distributions.");
        public double Entropy => throw new NotSupportedException("Entropy is not implemented for fitted distributions.");
        public Random RandomSource { get; set; } = MathNet.Numerics.Random.SystemRandomSource.Default;
    }
}
