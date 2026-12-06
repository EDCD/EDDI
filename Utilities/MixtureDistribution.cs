using MathNet.Numerics.Distributions;
using System;

namespace Utilities
{
    /// <summary>A probability-weighted mixture of two populations, rather than an average of their values.</summary>
    public sealed class MixtureDistribution : IUnivariateDistribution
    {
        public double FirstWeight { get; }
        public IUnivariateDistribution First { get; }
        public IUnivariateDistribution Second { get; }

        public MixtureDistribution(double firstWeight, IUnivariateDistribution first, IUnivariateDistribution second)
        {
            if (!double.IsFinite(firstWeight) || firstWeight <= 0 || firstWeight >= 1)
            {
                throw new ArgumentOutOfRangeException(nameof(firstWeight), "Both populations must have positive probability.");
            }
            First = first ?? throw new ArgumentNullException(nameof(first));
            Second = second ?? throw new ArgumentNullException(nameof(second));
            FirstWeight = firstWeight;
        }

        public double CumulativeDistribution(double x)
        {
            if (double.IsNegativeInfinity(x)) { return 0; }
            if (double.IsPositiveInfinity(x)) { return 1; }
            return FirstWeight * ComponentCdf(First, x) + (1 - FirstWeight) * ComponentCdf(Second, x);
        }

        private static double ComponentCdf(IUnivariateDistribution distribution, double x)
        {
            // Some MathNet positive-support CDFs throw below their minimum rather than
            // returning zero. Respect support when evaluating a mixed discrete/continuous CDF.
            if (distribution is IContinuousDistribution continuous)
            {
                if (x < continuous.Minimum) { return 0; }
                if (x >= continuous.Maximum) { return 1; }
            }
            if (distribution is IDiscreteDistribution discrete)
            {
                if (x < discrete.Minimum) { return 0; }
                if (x >= discrete.Maximum) { return 1; }
            }
            return distribution.CumulativeDistribution(x);
        }

        public double Mean => FirstWeight * First.Mean + (1 - FirstWeight) * Second.Mean;

        public double Variance => FirstWeight * (First.Variance + Math.Pow(First.Mean - Mean, 2))
                                  + (1 - FirstWeight) * (Second.Variance + Math.Pow(Second.Mean - Mean, 2));

        public double StdDev => Math.Sqrt(Variance);

        public double Skewness
        {
            get
            {
                var firstDelta = First.Mean - Mean;
                var secondDelta = Second.Mean - Mean;
                var thirdMoment = FirstWeight * (First.Skewness * Math.Pow(First.StdDev, 3)
                    + 3 * firstDelta * First.Variance + Math.Pow(firstDelta, 3))
                    + (1 - FirstWeight) * (Second.Skewness * Math.Pow(Second.StdDev, 3)
                    + 3 * secondDelta * Second.Variance + Math.Pow(secondDelta, 3));
                return thirdMoment / Math.Pow(StdDev, 3);
            }
        }

        public double Median
        {
            get
            {
                // The mixture median is bracketed by the component medians.
                var lower = Math.Min(First.Median, Second.Median);
                var upper = Math.Max(First.Median, Second.Median);
                // Cover the full finite double exponent range, including widely separated scales.
                for (var i = 0; i < 4096; i++)
                {
                    var middle = lower / 2 + upper / 2;
                    if (middle == lower || middle == upper) { break; }
                    if (CumulativeDistribution(middle) < 0.5) { lower = middle; }
                    else { upper = middle; }
                }
                return lower / 2 + upper / 2;
            }
        }

        // Component entropies cannot be averaged to obtain mixture entropy.
        public double Entropy => throw new NotSupportedException("Mixture entropy requires numerical integration.");

        public Random RandomSource { get; set; } = MathNet.Numerics.Random.SystemRandomSource.Default;
    }
}
