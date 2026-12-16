using System.ComponentModel.DataAnnotations;

namespace AISas.Api.Dtos;

/// <summary>Request body for registering a new account.</summary>
public class RegisterRequest
{
    [Required, EmailAddress, MaxLength(200)]
    public string Email { get; set; } = "";

    [Required, MinLength(8), MaxLength(100)]
    public string Password { get; set; } = "";
}

/// <summary>Request body for logging in.</summary>
public class LoginRequest
{
    [Required, EmailAddress, MaxLength(200)]
    public string Email { get; set; } = "";

    [Required, MaxLength(100)]
    public string Password { get; set; } = "";
}

/// <summary>Request body for refreshing tokens or logging out.</summary>
public class RefreshRequest
{
    [Required, MaxLength(200)]
    public string RefreshToken { get; set; } = "";
}

/// <summary>Tokens returned by login and refresh.</summary>
public sealed record TokenResponse(
    string AccessToken,
    DateTime AccessTokenExpiresAt,
    string RefreshToken,
    DateTime RefreshTokenExpiresAt,
    string TokenType = "Bearer");

/// <summary>
/// A user account as returned by the API. The password hash is never returned.
/// Children is filled for parents: the students whose data they may view.
/// </summary>
public sealed record UserResponse(
    int Id, string Email, string Role, DateTime CreatedAt, bool TwoFactorEnabled,
    IReadOnlyList<ChildResponse> Children);

/// <summary>A student linked to a parent account.</summary>
public sealed record ChildResponse(
    int Id, string FirstName, string LastName, string Email, IReadOnlyList<ApiLink> Links);

/// <summary>Request body for linking a parent to a student (admin only).</summary>
public class LinkChildRequest
{
    [Required]
    public int? StudentId { get; set; }
}

/// <summary>Request body for changing a user's role (admin only).</summary>
public class ChangeRoleRequest
{
    [Required]
    public string Role { get; set; } = "";
}

/// <summary>
/// Returned by login instead of tokens when the user has 2FA on. Send the token and a code
/// from the authenticator app to POST /api/auth/login/2fa.
/// </summary>
public sealed record TwoFactorRequiredResponse(string TwoFactorToken, DateTime ExpiresAt, bool RequiresTwoFactor = true);

/// <summary>Request body for the second login step.</summary>
public class TwoFactorLoginRequest
{
    [Required, MaxLength(2000)]
    public string TwoFactorToken { get; set; } = "";

    [Required, RegularExpression(@"^\d{6}$", ErrorMessage = "The code must be 6 digits.")]
    public string Code { get; set; } = "";
}

/// <summary>A 6-digit code from the authenticator app.</summary>
public class TwoFactorCodeRequest
{
    [Required, RegularExpression(@"^\d{6}$", ErrorMessage = "The code must be 6 digits.")]
    public string Code { get; set; } = "";
}

/// <summary>
/// What the authenticator app needs: scan the QR code, or type the secret by hand.
/// 2FA is not on until the first code is confirmed with POST /api/auth/2fa/enable.
/// </summary>
public sealed record TwoFactorSetupResponse(string Secret, string OtpAuthUri, string QrCodeDataUri);
