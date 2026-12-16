using System.ComponentModel.DataAnnotations;

namespace AISas.Api.Auth;

/// <summary>JWT settings, bound from the "Jwt" configuration section.</summary>
public class JwtOptions
{
    public const string SectionName = "Jwt";

    [Required] public string Issuer { get; set; } = "";
    [Required] public string Audience { get; set; } = "";

    /// <summary>
    /// HMAC-SHA256 secret. Not stored in appsettings.json: set it with the Jwt__SigningKey
    /// environment variable (production) or appsettings.Development.json (local only).
    /// </summary>
    [Required, MinLength(32)] public string SigningKey { get; set; } = "";

    [Range(1, 60)] public int AccessTokenMinutes { get; set; } = 15;
    [Range(1, 90)] public int RefreshTokenDays { get; set; } = 7;
}
