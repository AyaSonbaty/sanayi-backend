using System.Security.Cryptography;

namespace Sanayi.Application.Security;

/// <summary>Rules for the 6-digit one-time email code (verify email, reset password).</summary>
public static class OtpCode
{
    public const int Length = 6;
    public static readonly TimeSpan ValidFor = TimeSpan.FromMinutes(10);
    public const int MaxAttempts = 3;
    public static readonly TimeSpan ResendCooldown = TimeSpan.FromSeconds(60);

    /// <summary>Random 6 digits from a cryptographic generator, leading zeros kept ("004821").</summary>
    public static string Generate() =>
        RandomNumberGenerator.GetInt32(0, 1_000_000).ToString("D6");

    /// <summary>True when the text is exactly 6 Western digits.</summary>
    public static bool IsWellFormed(string? code)
    {
        if (code is null || code.Length != Length) return false;
        foreach (var ch in code)
            if (ch is < '0' or > '9') return false;
        return true;
    }

    /// <summary>Cleans what the user typed (spaces, Arabic-Indic digits) into 6 Western digits, or null.</summary>
    public static string? Normalize(string? input)
    {
        if (string.IsNullOrWhiteSpace(input)) return null;

        var chars = new List<char>(Length);
        foreach (var ch in input)
        {
            if (ch == ' ') continue;
            chars.Add(ch switch
            {
                >= '٠' and <= '٩' => (char)('0' + (ch - '٠')),
                >= '۰' and <= '۹' => (char)('0' + (ch - '۰')),
                _ => ch
            });
        }

        var s = new string(chars.ToArray());
        return IsWellFormed(s) ? s : null;
    }
}
