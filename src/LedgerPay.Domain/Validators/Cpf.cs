namespace LedgerPay.Domain;

public static class Cpf
{
    public static string Normalize(string value) =>
        value.Trim().Replace(".", "").Replace("-", "");

    public static bool IsValid(string value)
    {
        var digits = Normalize(value);

        // Repeated digits (e.g. 111.111.111-11) satisfy the checksum but are never issued.
        return digits.Length == 11
            && digits.All(char.IsAsciiDigit)
            && digits.Distinct().Count() > 1
            && digits[9] - '0' == CheckDigit(digits[..9])
            && digits[10] - '0' == CheckDigit(digits[..10]);
    }

    private static int CheckDigit(string digits)
    {
        var sum = digits.Select((digit, index) => (digit - '0') * (digits.Length + 1 - index)).Sum();
        var remainder = sum % 11;
        return remainder < 2 ? 0 : 11 - remainder;
    }
}
