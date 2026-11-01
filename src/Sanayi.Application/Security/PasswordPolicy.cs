using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Sanayi.Application.Security;

/// <summary>Password rules: 8+ characters, at least one letter and one digit (0-9).</summary>
public static class PasswordPolicy
{
    public const int MinLength = 8;
    public const int MaxLength = 128;

    public static bool HasMinLength(string? password) =>
        password is not null && password.Length >= MinLength;

    public static bool HasLetter(string? password) =>
        password is not null && password.Any(char.IsLetter);

    public static bool HasDigit(string? password) =>
        password is not null && password.Any(c => c is >= '0' and <= '9');

    public static bool IsValid(string? password) =>
        password is not null
        && password.Length <= MaxLength
        && HasMinLength(password)
        && HasLetter(password)
        && HasDigit(password);
}