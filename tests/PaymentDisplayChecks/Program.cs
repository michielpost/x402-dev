using x402dev.Server.Services;

static void Check(string? actual, string? expected, string name)
{
    if (actual != expected) throw new Exception("FAIL " + name + ": expected '" + expected + "', got '" + actual + "'");
    Console.WriteLine("PASS " + name);
}

// Six-decimal assets (USDC) keep the output they had before.
Check(PaymentAmountFormatter.Format("1000000", 6), "1", "1 USDC");
Check(PaymentAmountFormatter.Format("1500000", 6), "1.5", "1.5 USDC");
Check(PaymentAmountFormatter.Format("123", 6), "0.000123", "123 atomic USDC");

// Nano (nano:mainnet, asset XNO) has 30 decimals: 1 XNO = 10^30 raw. Dividing by 10^30
// in System.Decimal overflowed, so these amounts used to throw instead of being shown.
Check(PaymentAmountFormatter.Format("1000000000000000000000000000000", 30), "1", "1 XNO");
Check(PaymentAmountFormatter.Format("2500000000000000000000000000000", 30), "2.5", "2.5 XNO");
Check(PaymentAmountFormatter.Format("1000000000000000000000000", 30), "0.000001", "10^24 raw");
Check(PaymentAmountFormatter.Format("123456789000000000000000000000000", 30), "123.456789", "123.456789 XNO");

// Rounding to six places, half away from zero.
Check(PaymentAmountFormatter.Format("500000000000000000000000", 30), "0.000001", "half rounds up");
Check(PaymentAmountFormatter.Format("499999999999999999999999", 30), "0", "below half rounds down");
Check(PaymentAmountFormatter.Format("1", 30), "0", "1 raw");

// An integer amount too large for System.Decimal is still shown.
Check(PaymentAmountFormatter.Format("100000000000000000000000000000", 6), "100000000000000000000000", "amount above decimal range");

// Unreadable input gives no formatted amount, as before.
Check(PaymentAmountFormatter.Format("abc", 6), null, "not a number");
Check(PaymentAmountFormatter.Format("", 30), null, "empty");
Check(PaymentAmountFormatter.Format(null, 30), null, "null");
Check(PaymentAmountFormatter.Format("-5", 30), null, "negative atomic amount");
Check(PaymentAmountFormatter.Format("1000000", -1), null, "negative decimals");
Check(PaymentAmountFormatter.Format(new string('9', 81), 30), null, "amount text longer than 80 characters");
