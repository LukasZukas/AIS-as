using System.ComponentModel.DataAnnotations;

namespace AISas.Api.Auth;

/// <summary>Two-factor settings, bound from the "TwoFactor" configuration section.</summary>
public class TwoFactorOptions
{
    public const string SectionName = "TwoFactor";

    /// <summary>Name shown above the code in the authenticator app.</summary>
    [Required] public string Issuer { get; set; } = "AISas";

    /// <summary>
    /// Base64 of a 32-byte AES key that encrypts TOTP secrets in the database. Like the JWT
    /// key it is not in appsettings.json: use TwoFactor__EncryptionKey in production.
    /// </summary>
    [Required] public string EncryptionKey { get; set; } = "";

    /// <summary>How long the intermediate token from login is valid for entering the code.</summary>
    [Range(1, 15)] public int LoginTokenMinutes { get; set; } = 5;

    [Range(1, 20)] public int MaxFailedAttempts { get; set; } = 5;
    [Range(1, 60)] public int LockoutMinutes { get; set; } = 5;
}
