using System.Text;
using System.Text.RegularExpressions;

namespace Sanayi.Application.Common;

/// <summary>
/// Egyptian mobile numbers: 11 digits starting 010, 011, 012 or 015.
/// Always normalised to +20XXXXXXXXXX (13 characters) before any lookup or save.
/// </summary>
public static class PhoneNumber
{
    private static readonly Regex Local = new(@"^01[0125]\d{8}$", RegexOptions.Compiled);

    /// <summary>
    /// Accepts 01012345678, +201012345678, 201012345678, 00201012345678, with spaces/dashes,
    /// and Arabic-Indic digits. Returns false when the number is not a valid Egyptian mobile.
    /// </summary>
    public static bool TryNormalize(string? input, out string normalized)
    {
        normalized = string.Empty;
        if (string.IsNullOrWhiteSpace(input)) return false;

        var sb = new StringBuilder(input.Length);
        foreach (var ch in input.Trim())
        {
            if (ch is ' ' or '-' or '(' or ')') continue;
            sb.Append(ToWesternDigit(ch));
        }

        var s = sb.ToString();
        if (s.StartsWith("+20")) s = "0" + s[3..];
        else if (s.StartsWith("0020")) s = "0" + s[4..];
        else if (s.StartsWith("20") && s.Length == 12) s = "0" + s[2..];

        if (!Local.IsMatch(s)) return false;

        normalized = "+20" + s[1..];
        return true;
    }

    private static char ToWesternDigit(char ch) => ch switch
    {
        >= '٠' and <= '٩' => (char)('0' + (ch - '٠')), // Arabic-Indic
        >= '۰' and <= '۹' => (char)('0' + (ch - '۰')), // Eastern Arabic-Indic
        _ => ch
    };
}
