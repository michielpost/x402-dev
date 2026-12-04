using System.Globalization;
using System.Numerics;

namespace x402dev.Server.Services
{
    /// <summary>
    /// Formats an x402 payment requirement amount (an integer in the asset's smallest unit)
    /// for display with up to six fractional digits.
    /// </summary>
    /// <remarks>
    /// System.Decimal holds at most about 7.9e28, so dividing by 10^decimals in decimal
    /// overflows for assets with more than 28 decimals (Nano's XNO has 30: 1 XNO = 10^30 raw)
    /// and for large integer amounts. Those cases are formatted with BigInteger arithmetic,
    /// rounding half away from zero like decimal's "0.######" format does.
    /// </remarks>
    public static class PaymentAmountFormatter
    {
        private const int MaxFractionDigits = 6;

        // decimal.MaxValue is about 7.9e28, so 10^28 is the largest power of ten it holds.
        private const int MaxDecimalScale = 28;

        // Amounts come from crawled 402 responses; longer text is not a real price.
        private const int MaxAmountLength = 80;

        /// <summary>
        /// Returns the amount divided by 10^decimals as text ("0.######" style), or null when
        /// the amount cannot be read as a number or decimals is negative.
        /// </summary>
        public static string? Format(string? amount, int decimals)
        {
            if (string.IsNullOrWhiteSpace(amount) || amount.Length > MaxAmountLength || decimals < 0)
            {
                return null;
            }

            if (decimals <= MaxDecimalScale
                && decimal.TryParse(amount, NumberStyles.Number, CultureInfo.InvariantCulture, out var value))
            {
                return (value / Pow10Decimal(decimals)).ToString("0.######", CultureInfo.InvariantCulture);
            }

            if (BigInteger.TryParse(amount, NumberStyles.None, CultureInfo.InvariantCulture, out var atomic))
            {
                return FormatAtomic(atomic, decimals);
            }

            return null;
        }

        private static decimal Pow10Decimal(int exponent)
        {
            decimal result = 1m;
            for (int i = 0; i < exponent; i++)
            {
                result *= 10m;
            }
            return result;
        }

        private static string FormatAtomic(BigInteger atomic, int decimals)
        {
            BigInteger unit = BigInteger.Pow(10, decimals);
            BigInteger fractionScale = BigInteger.Pow(10, MaxFractionDigits);

            // Round to MaxFractionDigits places, half away from zero (atomic is never negative here).
            BigInteger scaled = BigInteger.DivRem(atomic * fractionScale, unit, out BigInteger remainder);
            if (remainder * 2 >= unit)
            {
                scaled += 1;
            }

            BigInteger whole = BigInteger.DivRem(scaled, fractionScale, out BigInteger fraction);
            string wholeText = whole.ToString(CultureInfo.InvariantCulture);
            if (fraction.IsZero)
            {
                return wholeText;
            }

            string fractionText = fraction.ToString(CultureInfo.InvariantCulture)
                .PadLeft(MaxFractionDigits, '0')
                .TrimEnd('0');
            return wholeText + "." + fractionText;
        }
    }
}
