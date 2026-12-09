using MathNet.Numerics.Distributions;
using System;

namespace Utilities
{
    public class Probability
    {
        /// <summary> Provide the cumulative probability that a value will be equal to or lower than that supplied </summary>
        public static decimal? CumulativeP(IUnivariateDistribution distribution, decimal? val)
        {
            return val == null || distribution == null ? null : ToPercentage(CumulativeAt(distribution, (double)val.Value));
        }

        /// <summary>Percentile of a duration, folding a signed reference distribution around zero.</summary>
        public static decimal? CumulativeAbsoluteP(IUnivariateDistribution distribution, decimal? val)
        {
            if (val == null || distribution == null) { return null; }
            var magnitude = Math.Abs((double)val.Value);
            // Include atoms at both -magnitude and +magnitude, including an atom at zero.
            var probability = CumulativeAt(distribution, magnitude) - CumulativeBefore(distribution, -magnitude);
            return ToPercentage(probability);
        }

        /// <summary>Percentage at or above the supplied value, including any population tied at that value.
        /// This is not 100 minus CumulativeP: that would exclude ties and subtract an already rounded percentile.</summary>
        public static decimal? UpperTailP(IUnivariateDistribution distribution, decimal? val)
        {
            if (val == null || distribution == null) { return null; }
            return ToPercentage(1 - CumulativeBefore(distribution, (double)val.Value));
        }

        internal static double CumulativeBefore(IUnivariateDistribution distribution, double value)
        {
            // Continuous models have no tied population. Using an adjacent floating-point value
            // would manufacture a tiny upper percentage at their exact maximum support.
            if (distribution is IContinuousDistribution) { return CumulativeAt(distribution, value); }
            if (distribution is MixtureDistribution mixture)
            {
                return (mixture.FirstWeight * CumulativeBefore(mixture.First, value))
                    + ((1 - mixture.FirstWeight) * CumulativeBefore(mixture.Second, value));
            }
            if (distribution is FittedDistribution fitted) { return fitted.CumulativeDistributionBefore(value); }
            return CumulativeAt(distribution, Math.BitDecrement(value));
        }

        internal static double CumulativeAt(IUnivariateDistribution distribution, double value)
        {
            // Respect support: some positive-support MathNet CDFs throw below their minimum.
            if (distribution is IContinuousDistribution continuous)
            {
                if (value < continuous.Minimum) { return 0; }
                if (value >= continuous.Maximum) { return 1; }
            }
            if (distribution is IDiscreteDistribution discrete)
            {
                if (value < discrete.Minimum) { return 0; }
                if (value >= discrete.Maximum) { return 1; }
            }
            return distribution.CumulativeDistribution(value);
        }

        // Convert the model's floating-point estimate to a scalar percentage without display rounding.
        private static decimal ToPercentage(double probability) => (decimal)Math.Clamp(probability, 0, 1) * 100M;
    }
}
