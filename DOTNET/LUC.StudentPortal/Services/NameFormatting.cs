using System.Globalization;
using System.Text.RegularExpressions;

namespace LUC.StudentPortal.Services;

internal static class NameFormatting
{
    public static string ToTitleCase(string value)
    {
        var titleCase = CultureInfo.InvariantCulture.TextInfo
            .ToTitleCase(value.Trim().ToLowerInvariant());

        return Regex.Replace(titleCase, @"(?<=['’])\p{L}",
            match => match.Value.ToUpperInvariant());
    }
}
