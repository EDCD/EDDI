using MathNet.Numerics;
using MathNet.Numerics.Distributions;
using MathNet.Numerics.Integration;
using System;
using System.Linq;

namespace Utilities
{
    public sealed partial class FittedDistribution
    {
        private (double Lower, double Upper) Support()
        {
            var positive = (family == FittedDistributionFamily.QuantileLinearCdf && logCoordinates) || family is FittedDistributionFamily.LogNormal
                or FittedDistributionFamily.LogNormalMixture or FittedDistributionFamily.ThreeLogNormalMixture
                or FittedDistributionFamily.LogNormalStudentMixture or FittedDistributionFamily.Weibull;
            var lo = positive ? 0 : double.NegativeInfinity;
            var hi = double.PositiveInfinity;
            if (family is FittedDistributionFamily.BetaMixture or FittedDistributionFamily.CoreTwoBetaTail) { lo = 0; hi = 1; }
            if (family == FittedDistributionFamily.Uniform) { lo = 0; hi = 360; }
            return (Math.Max(lo, lower ?? lo), Math.Min(hi, upper ?? hi));
        }

        private double CalculateMedian()
        {
            // An atom can straddle 0.5. Test it explicitly to return the exact stored value.
            foreach (var value in atoms.Distinct().Order())
            {
                var before = MedianCdf(Math.BitDecrement(value));
                if (before < .5 && MedianCdf(value) >= .5) return value;
            }
            if (recordingSteps != 0)
            {
                long lo = 0, hi = recordingSteps - 1;
                while (lo < hi)
                {
                    var mid = lo + ((hi - lo) / 2);
                    if (MedianCdf(mid / (double)recordingSteps) < .5) lo = mid + 1;
                    else hi = mid;
                }
                return lo / (double)recordingSteps;
            }
            var (Lower, Upper) = Support();
            var left = Math.Min(-1, double.IsFinite(Lower) ? Lower : -1);
            var right = Math.Max(1, double.IsFinite(Upper) ? Upper : 1);
            if (atoms.Length != 0) { left = Math.Min(left, atoms.Min()); right = Math.Max(right, atoms.Max()); }
            while (MedianCdf(left) >= .5)
            {
                if (left == double.MinValue) return double.NegativeInfinity;
                left = Math.Max(double.MinValue, left * 2);
            }
            while (MedianCdf(right) < .5)
            {
                if (right == double.MaxValue) return double.PositiveInfinity;
                right = Math.Min(double.MaxValue, right * 2);
            }
            for (var i = 0; i < 4096; i++)
            {
                var middle = (left / 2) + (right / 2);
                if (middle == left || middle == right) break;
                if (MedianCdf(middle) < .5) left = middle;
                else right = middle;
            }
            return right;
        }

        private double MedianCdf(double x)
        {
            if (family is not (FittedDistributionFamily.StudentT or FittedDistributionFamily.NormalStudentMixture or FittedDistributionFamily.LogNormalStudentMixture))
                return CumulativeDistribution(x);
            // The usual complementary-beta Student CDF has an artificial plateau near
            // the location (z*z is lost when added to nu). Use the central beta form
            // for inversion only; percentile evaluation remains unchanged.
            double T(double z, double mu, double sigma, double nu)
            {
                var t = (z - mu) / sigma;
                var ratio = Math.Abs(t) / Math.Sqrt(nu);
                // Retain the complementary form in the tails, where a central
                // beta argument can round to one despite substantial tail mass.
                if (ratio > 1) return StudentT.CDF(mu, sigma, nu, z);
                var y = ratio * ratio / (1 + (ratio * ratio));
                return .5 + (Math.Sign(t) * .5 * Beta.CDF(.5, nu / 2, y));
            }
            double R(double z) => family switch
            {
                FittedDistributionFamily.StudentT => T(z, p[0], p[1], p[2]),
                FittedDistributionFamily.NormalStudentMixture => (p[0] * Normal.CDF(p[1], p[2], z)) + ((1 - p[0]) * T(z, p[3], p[4], p[5])),
                _ => z <= 0 ? 0 : (p[0] * Normal.CDF(p[1], p[2], Math.Log(z))) + ((1 - p[0]) * T(Math.Log(z), p[3], p[4], p[5]))
            };
            var lo = lower.HasValue ? R(lower.Value) : 0;
            var mass = (upper.HasValue ? R(upper.Value) : 1) - lo;
            double F(double z) => z <= lower ? 0 : z >= upper ? 1 : (R(z) - lo) / mass;
            double cdf;
            if (recordingSteps == 0) cdf = F(x);
            else if (x <= 0) cdf = 0;
            else if (x >= 1) cdf = 1;
            else
            {
                var k = (long)Math.Floor(x * recordingSteps);
                if (x >= (k + 1) / (double)recordingSteps) k++;
                if (x < k / (double)recordingSteps) k--;
                var a = F(.5 / recordingSteps); var b = F(1 - (.5 / recordingSteps));
                cdf = k < 1 ? 0 : k >= recordingSteps - 1 ? 1 : (F((k + .5) / recordingSteps) - a) / (b - a);
            }
            var result = continuousWeight * cdf;
            for (var i = 0; i < atoms.Length; i++) if (x >= atoms[i]) result += atomWeights[i];
            return Math.Clamp(result, 0, 1);
        }

        private double CalculateMean()
        {
            double continuous;
            if (recordingSteps != 0)
            {
                if (recordingSteps <= 1000000)
                {
                    // E[K] = 1 + sum P(K > k), for K in 1..steps-1. Compensated summation.
                    double sum = 1, correction = 0;
                    for (long k = 1; k < recordingSteps - 1; k++)
                    {
                        var term = 1 - Conditional(k / (double)recordingSteps) - correction;
                        var next = sum + term;
                        correction = next - sum - term;
                        sum = next;
                    }
                    continuous = sum / recordingSteps;
                }
                else
                {
                    // Much finer grids must not require billions of evaluations.
                    continuous = DoubleExponentialTransformation.Integrate(x => 1 - Conditional(x), 0, 1, 1e-10);
                }
            }
            else
            {
                var (Lower, Upper) = Support();
                continuous = FirstMoment(Lower, Upper) / latentMass;
            }
            double result = 0, compensation = 0;
            void Add(double value)
            {
                var next = result + value;
                if (double.IsFinite(next) && double.IsFinite(result) && double.IsFinite(value))
                    compensation += Math.Abs(result) >= Math.Abs(value) ? result - next + value : value - next + result;
                else compensation = 0;
                result = next;
            }
            Add(continuousWeight * continuous);
            for (var i = 0; i < atoms.Length; i++) if (atomWeights[i] != 0) Add(atomWeights[i] * atoms[i]);
            return result + compensation;
        }

        private static double Mix(double weight, Func<double> first, Func<double> second) =>
            weight == 0 ? second() : weight == 1 ? first() : (weight * first()) + ((1 - weight) * second());

        private static double NormalMoment(double mu, double sigma, double a, double b)
        {
            var probability = a > mu ? Normal.CDF(-mu, sigma, -a) - Normal.CDF(-mu, sigma, -b)
                : Normal.CDF(mu, sigma, b) - Normal.CDF(mu, sigma, a);
            return (mu * probability) + (sigma * (Normal.PDF(0, 1, (a - mu) / sigma) - Normal.PDF(0, 1, (b - mu) / sigma)));
        }

        private static double StudentMoment(double mu, double sigma, double nu, double a, double b)
        {
            if (nu <= 1 && (!double.IsFinite(a) || !double.IsFinite(b)))
                return !double.IsFinite(a) && !double.IsFinite(b) ? double.NaN : !double.IsFinite(b) ? double.PositiveInfinity : double.NegativeInfinity;
            var za = (a - mu) / sigma;
            var zb = (b - mu) / sigma;
            var probability = StudentT.CDF(mu, sigma, nu, b) - StudentT.CDF(mu, sigma, nu, a);
            var c = Math.Exp(SpecialFunctions.GammaLn((nu + 1) / 2) - SpecialFunctions.GammaLn(nu / 2)) / Math.Sqrt(nu * Math.PI);
            double LogSquare(double z)
            {
                var scaled = Math.Abs(z / Math.Sqrt(nu));
                return scaled > 1e150 ? 2 * Math.Log(scaled) : Math.Log(1 + (scaled * scaled));
            }
            var first = nu == 1
                ? c * nu / 2 * (LogSquare(zb) - LogSquare(za))
                : c * nu / (nu - 1) * DifferenceExp((1 - nu) / 2 * LogSquare(za), (1 - nu) / 2 * LogSquare(zb));
            return (mu * probability) + (sigma * first);
        }

        private static double BetaMoment(double alpha, double beta, double offset, double scale, double a, double b)
        {
            var lo = Math.Clamp((a - offset) / scale, 0, 1);
            var hi = Math.Clamp((b - offset) / scale, 0, 1);
            return (offset * (Beta.CDF(alpha, beta, hi) - Beta.CDF(alpha, beta, lo)))
                   + (scale * alpha / (alpha + beta) * (Beta.CDF(alpha + 1, beta, hi) - Beta.CDF(alpha + 1, beta, lo)));
        }

        private static double BoundedMoment(Func<double, double> cdf, double a, double b)
        {
            var fa = cdf(a); var fb = cdf(b);
            return (a * (fb - fa)) + ((b - a) * DoubleExponentialTransformation.Integrate(t => fb - cdf(a + ((b - a) * t)), 0, 1, 1e-10));
        }

        private double FirstMoment(double a, double b)
        {
            double L(int i)
            {
                var mu = p[i]; var sigma = p[i + 1];
                if (a == 0 && double.IsPositiveInfinity(b)) return Math.Exp(mu + (sigma * sigma / 2));
                var shift = mu + (sigma * sigma);
                var probability = Math.Log(a) > shift
                    ? Normal.CDF(-shift, sigma, -Math.Log(a)) - Normal.CDF(-shift, sigma, -Math.Log(b))
                    : Normal.CDF(shift, sigma, Math.Log(b)) - Normal.CDF(shift, sigma, Math.Log(a));
                var value = Math.Exp(mu + (sigma * sigma / 2)) * probability;
                return !double.IsFinite(value) && double.IsFinite(b)
                    ? BoundedMoment(x => x <= 0 ? 0 : LogNormal.CDF(mu, sigma, x), a, b) : value;
            }
            double B(int i, double offset = 0, double scale = 1) => BetaMoment(p[i], p[i + 1], offset, scale, a, b);
            switch (family)
            {
                case FittedDistributionFamily.LogNormal: return L(0);
                case FittedDistributionFamily.LogNormalMixture: return Mix(p[0], () => L(1), () => L(3));
                case FittedDistributionFamily.ThreeLogNormalMixture:
                    return (p[0] == 0 ? 0 : p[0] * L(2)) + (p[1] == 0 ? 0 : p[1] * L(4)) + (p[0] + p[1] == 1 ? 0 : (1 - p[0] - p[1]) * L(6));
                case FittedDistributionFamily.StudentT: return StudentMoment(p[0], p[1], p[2], a, b);
                case FittedDistributionFamily.NormalStudentMixture:
                    return Mix(p[0], () => NormalMoment(p[1], p[2], a, b), () => StudentMoment(p[3], p[4], p[5], a, b));
                case FittedDistributionFamily.LogNormalStudentMixture:
                    return Mix(p[0], () => L(1), () => double.IsPositiveInfinity(b) ? double.PositiveInfinity
                        : BoundedMoment(x => x <= 0 ? 0 : StudentT.CDF(p[3], p[4], p[5], Math.Log(x)), a, b));
                case FittedDistributionFamily.Weibull:
                    var shape = 1 + (1 / p[0]);
                    if (double.IsPositiveInfinity(shape) && double.IsPositiveInfinity(b)) return double.PositiveInfinity;
                    var ga = Math.Pow(a / p[1], p[0]);
                    var gb = Math.Pow(b / p[1], p[0]);
                    var probability = ga > shape
                        ? SpecialFunctions.GammaUpperRegularized(shape, ga) - (double.IsPositiveInfinity(gb) ? 0 : SpecialFunctions.GammaUpperRegularized(shape, gb))
                        : (double.IsPositiveInfinity(gb) ? 1 : SpecialFunctions.GammaLowerRegularized(shape, gb)) - SpecialFunctions.GammaLowerRegularized(shape, ga);
                    var moment = p[1] * SpecialFunctions.Gamma(shape) * probability;
                    return !double.IsFinite(moment) && double.IsFinite(b)
                        ? BoundedMoment(x => x <= 0 ? 0 : Weibull.CDF(p[0], p[1], x), a, b) : moment;
                case FittedDistributionFamily.BetaMixture: return Mix(p[0], () => B(1), () => B(3));
                case FittedDistributionFamily.ScaledBeta: return B(0, lower.Value, upper.Value - lower.Value);
                case FittedDistributionFamily.ThreeScaledBetaMixture:
                    return (p[0] * B(2, lower.Value, upper.Value - lower.Value)) + (p[1] * B(4, lower.Value, upper.Value - lower.Value)) + ((1 - p[0] - p[1]) * B(6, lower.Value, upper.Value - lower.Value));
                case FittedDistributionFamily.CoreTwoBetaTail:
                    return (p[0] * Mix(p[1], () => B(2, 0, .2), () => B(4, 0, .2))) + ((1 - p[0]) * B(6, .2, .8));
                case FittedDistributionFamily.NormalUniformMixture:
                    return Mix(p[0], () => NormalMoment(p[1], p[2], a, b) / (Normal.CDF(p[1], p[2], upper.Value) - Normal.CDF(p[1], p[2], lower.Value)), () => (b - a) * ((a / 2) + (b / 2)) / (upper.Value - lower.Value));
                case FittedDistributionFamily.Uniform: return (b - a) * ((a / 2) + (b / 2)) / 360;
                case FittedDistributionFamily.QuantileLinearCdf: return QuantileMoment(a, b);
                default: throw new InvalidOperationException();
            }
        }

        private static double ExpMinusOne(double x) => Math.Abs(x) > 1e-5 ? Math.Exp(x) - 1 : x * (1 + (x * (.5 + (x * ((1.0 / 6) + (x / 24))))));

        private static double DifferenceExp(double a, double b) => a == b ? 0 : a > b
            ? Math.Exp(a) * -ExpMinusOne(b - a) : -Math.Exp(b) * -ExpMinusOne(a - b);

        private static double ExponentialIntegral(double logCoefficient, double rate, double a, double b)
        {
            if (rate == 0) return Math.Exp(logCoefficient + Math.Log(b - a));
            if ((rate > 0 && double.IsPositiveInfinity(b)) || (rate < 0 && double.IsNegativeInfinity(a))) return double.PositiveInfinity;
            var anchor = rate > 0 ? b : a;
            var other = rate > 0 ? a : b;
            return Math.Exp(logCoefficient + (rate * anchor) + Math.Log(-ExpMinusOne(rate * (other - anchor))) - Math.Log(Math.Abs(rate)));
        }

        private double QuantileMoment(double a, double b)
        {
            if (logCoordinates) { a = Math.Log(a); b = Math.Log(b); }
            var leftScale = Math.Max(1e-12, .01 * (p[1] - p[0]) / (Probabilities[1] - .01));
            var rightScale = Math.Max(1e-12, .01 * (p[^1] - p[^2]) / (.99 - Probabilities[^2]));
            double sum = 0;
            var hi = Math.Min(b, p[0]);
            if (a < hi)
            {
                if (logCoordinates) sum += ExponentialIntegral(Math.Log(.01 / leftScale) + p[0], 1 + (1 / leftScale), a - p[0], hi - p[0]);
                else sum += .01 * ((Math.Exp((hi - p[0]) / leftScale) * (hi - leftScale)) - (double.IsNegativeInfinity(a) ? 0 : Math.Exp((a - p[0]) / leftScale) * (a - leftScale)));
            }
            for (var i = 1; i < p.Length; i++)
            {
                var lo = Math.Max(a, p[i - 1]); hi = Math.Min(b, p[i]);
                if (lo >= hi) continue;
                var density = (Probabilities[i] - Probabilities[i - 1]) / (p[i] - p[i - 1]);
                sum += logCoordinates ? ExponentialIntegral(Math.Log(density), 1, lo, hi) : density * (hi - lo) * ((lo / 2) + (hi / 2));
            }
            var right = Math.Max(a, p[^1]);
            if (right < b)
            {
                if (logCoordinates) sum += ExponentialIntegral(Math.Log(.01 / rightScale) + p[^1], 1 - (1 / rightScale), right - p[^1], b - p[^1]);
                else sum += .01 * ((Math.Exp(-(right - p[^1]) / rightScale) * (right + rightScale)) - (double.IsPositiveInfinity(b) ? 0 : Math.Exp(-(b - p[^1]) / rightScale) * (b + rightScale)));
            }
            return sum;
        }
    }
}
