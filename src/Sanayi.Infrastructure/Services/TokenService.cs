using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;
using Sanayi.Domain.Entities;
using Sanayi.Infrastructure.Settings;

namespace Sanayi.Infrastructure.Services;

public interface ITokenService
{
    /// <summary>Short-lived JWT (15 min) that the app sends on every request.</summary>
    (string Token, DateTime ExpiresAt) CreateAccessToken(User user, DateTime now);

    /// <summary>Random refresh token. Raw goes to the app once; only Hash is stored in the database.</summary>
    (string Raw, string Hash, DateTime ExpiresAt) CreateRefreshToken(DateTime now);

    string HashRefreshToken(string raw);
}

public sealed class TokenService : ITokenService
{
    private readonly JwtOptions _options;
    private readonly SigningCredentials _credentials;
    private readonly JwtSecurityTokenHandler _handler = new();

    public TokenService(IOptions<JwtOptions> options)
    {
        _options = options.Value;
        _credentials = new SigningCredentials(_options.CreateSigningKey(), SecurityAlgorithms.HmacSha256);
    }

    public (string Token, DateTime ExpiresAt) CreateAccessToken(User user, DateTime now)
    {
        var expires = now.AddMinutes(_options.AccessTokenMinutes);

        var claims = new List<Claim>
        {
            new(JwtRegisteredClaimNames.Sub, user.Id.ToString()),
            new(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString()),
            new(JwtRegisteredClaimNames.Email, user.Email),
            new("role", user.Role.ToString())
        };

        var jwt = new JwtSecurityToken(
            issuer: _options.Issuer,
            audience: _options.Audience,
            claims: claims,
            notBefore: now,
            expires: expires,
            signingCredentials: _credentials);

        return (_handler.WriteToken(jwt), expires);
    }

    public (string Raw, string Hash, DateTime ExpiresAt) CreateRefreshToken(DateTime now)
    {
        var raw = Convert.ToBase64String(RandomNumberGenerator.GetBytes(32))
            .TrimEnd('=').Replace('+', '-').Replace('/', '_');

        return (raw, HashRefreshToken(raw), now.AddDays(_options.RefreshTokenDays));
    }

    public string HashRefreshToken(string raw) =>
        Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(raw)));
}