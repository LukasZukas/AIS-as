using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using AISas.Api.tables;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;

namespace AISas.Api.Auth;

/// <summary>Creates access tokens (JWT) and refresh tokens (random strings).</summary>
public class TokenService
{
    private readonly JwtOptions _options;
    private readonly SigningCredentials _credentials;

    public TokenService(IOptions<JwtOptions> options)
    {
        _options = options.Value;
        _credentials = new SigningCredentials(CreateSigningKey(_options), SecurityAlgorithms.HmacSha256);
    }

    public static SymmetricSecurityKey CreateSigningKey(JwtOptions options) =>
        new(Encoding.UTF8.GetBytes(options.SigningKey));

    /// <summary>
    /// A short-lived, signed JWT. Claims: sub (user id), email, role, sid (login session) and
    /// jti (unique token id). Signed with HMAC-SHA256, so it cannot be changed without the key.
    /// </summary>
    public (string Token, DateTime ExpiresAt) CreateAccessToken(User user, Guid sessionId)
    {
        var now = DateTime.UtcNow;
        var expiresAt = now.AddMinutes(_options.AccessTokenMinutes);
        var claims = new[]
        {
            new Claim(JwtRegisteredClaimNames.Sub, user.Id.ToString()),
            new Claim(JwtRegisteredClaimNames.Email, user.Email),
            new Claim(AuthClaims.Role, user.Role),
            new Claim(JwtRegisteredClaimNames.Sid, sessionId.ToString()),
            new Claim(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString())
        };

        var token = new JwtSecurityToken(
            issuer: _options.Issuer,
            audience: _options.Audience,
            claims: claims,
            notBefore: now,
            expires: expiresAt,
            signingCredentials: _credentials);
        return (new JwtSecurityTokenHandler().WriteToken(token), expiresAt);
    }

    // The intermediate token has its own audience, so the API never accepts it as an access token.
    private string TwoFactorAudience => _options.Audience + ":2fa";

    /// <summary>
    /// A short-lived token returned by login when 2FA is on. It only proves that the password
    /// was correct; together with a TOTP code it can be exchanged for real tokens.
    /// </summary>
    public (string Token, DateTime ExpiresAt) CreateTwoFactorToken(User user, int minutes)
    {
        var now = DateTime.UtcNow;
        var expiresAt = now.AddMinutes(minutes);
        var token = new JwtSecurityToken(
            issuer: _options.Issuer,
            audience: TwoFactorAudience,
            claims: [new Claim(JwtRegisteredClaimNames.Sub, user.Id.ToString()),
                     new Claim(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString())],
            notBefore: now,
            expires: expiresAt,
            signingCredentials: _credentials);
        return (new JwtSecurityTokenHandler().WriteToken(token), expiresAt);
    }

    /// <summary>Returns the user id from a valid intermediate 2FA token, or null.</summary>
    public async Task<int?> ValidateTwoFactorToken(string token)
    {
        var result = await new Microsoft.IdentityModel.JsonWebTokens.JsonWebTokenHandler().ValidateTokenAsync(token, new TokenValidationParameters
        {
            ValidIssuer = _options.Issuer,
            ValidAudience = TwoFactorAudience,
            IssuerSigningKey = _credentials.Key,
            ValidAlgorithms = [SecurityAlgorithms.HmacSha256],
            ClockSkew = TimeSpan.FromSeconds(30)
        });
        return result.IsValid
            && result.Claims.TryGetValue(JwtRegisteredClaimNames.Sub, out var sub)
            && int.TryParse(sub?.ToString(), out var userId)
            ? userId : null;
    }

    /// <summary>A long-lived refresh token: 64 random bytes. Only its hash is saved.</summary>
    public (string Token, DateTime ExpiresAt) CreateRefreshToken() =>
        (Convert.ToBase64String(RandomNumberGenerator.GetBytes(64)),
         DateTime.UtcNow.AddDays(_options.RefreshTokenDays));

    public static string Hash(string refreshToken) =>
        Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(refreshToken)));
}
