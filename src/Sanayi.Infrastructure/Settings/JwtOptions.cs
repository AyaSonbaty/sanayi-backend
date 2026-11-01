using System.Text;
using Microsoft.IdentityModel.Tokens;

namespace Sanayi.Infrastructure.Settings;

public sealed class JwtOptions
{
    public const string SectionName = "Jwt";

    public string Issuer { get; set; } = "sanayi-api";
    public string Audience { get; set; } = "sanayi-app";

    /// <summary>Secret used to sign tokens. Comes from user-secrets, never from a committed file.</summary>
    public string Key { get; set; } = string.Empty;

    public int AccessTokenMinutes { get; set; } = 15;
    public int RefreshTokenDays { get; set; } = 30;

    public SymmetricSecurityKey CreateSigningKey()
    {
        if (Encoding.UTF8.GetByteCount(Key) < 32)
            throw new InvalidOperationException(
                "Jwt:Key is missing or shorter than 32 bytes. Set it with: dotnet user-secrets set \"Jwt:Key\" <random text>");

        return new SymmetricSecurityKey(Encoding.UTF8.GetBytes(Key));
    }
}