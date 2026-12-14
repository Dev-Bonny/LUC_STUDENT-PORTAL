using System.Text.RegularExpressions;

namespace LUC.StudentPortal.Services;

public static class PhoneNumbers
{
    // 0712345678, 0112345678, 254712345678 and +254712345678 are all Kenyan mobiles.
    private static readonly Regex KenyanMobile =
        new(@"^(?:\+?254|0)([17]\d{8})$", RegexOptions.Compiled);

    // Anything else must be international format: + and 8 to 15 digits.
    private static readonly Regex International =
        new(@"^\+\d{8,15}$", RegexOptions.Compiled);

    public static bool TryNormalize(string? input, out string normalized)
    {
        normalized = string.Empty;
        if (string.IsNullOrWhiteSpace(input))
            return false;

        var cleaned = Regex.Replace(input, @"[\s\-\(\)]", "");

        var kenyan = KenyanMobile.Match(cleaned);
        if (kenyan.Success)
        {
            normalized = "+254" + kenyan.Groups[1].Value;
            return true;
        }

        if (cleaned.StartsWith("+254", StringComparison.Ordinal))
            return false;

        if (International.IsMatch(cleaned))
        {
            normalized = cleaned;
            return true;
        }

        return false;
    }
}