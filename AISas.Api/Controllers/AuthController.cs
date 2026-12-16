using AisAs.Api.Data;
using AISas.Api.Auth;
using AISas.Api.Dtos;
using AISas.Api.tables;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.EntityFrameworkCore;

namespace AISas.Api.Controllers;

/// <summary>Registration, login, token refresh and logout.</summary>
[ApiController]
[Route("api/auth")]
public class AuthController : ControllerBase
{
    private readonly AppDbContext _db;
    private readonly TokenService _tokens;
    private readonly IPasswordHasher<User> _hasher;
    private readonly TwoFactorService _twoFactor;

    public AuthController(AppDbContext db, TokenService tokens, IPasswordHasher<User> hasher, TwoFactorService twoFactor)
    {
        _db = db;
        _tokens = tokens;
        _hasher = hasher;
        _twoFactor = twoFactor;
    }

    /// <summary>Name of the rate-limiting policy for endpoints that can be used to guess passwords or codes.</summary>
    public const string RateLimitPolicy = "auth";

    private ObjectResult InvalidCode() =>
        Problem(title: "Invalid code",
                detail: "The two-factor code is wrong, expired or was already used.",
                statusCode: StatusCodes.Status401Unauthorized);

    private ObjectResult LockedOut(User user) =>
        Problem(title: "Too many invalid codes",
                detail: $"Too many wrong codes. Try again after {user.TwoFactorLockoutEnd:yyyy-MM-dd HH:mm:ss} UTC.",
                statusCode: StatusCodes.Status429TooManyRequests);

    private ObjectResult InvalidRefreshToken() =>
        Problem(title: "Invalid refresh token",
                detail: "The refresh token is unknown, expired or revoked. Log in again.",
                statusCode: StatusCodes.Status401Unauthorized);

    /// <summary>
    /// Create an account. Every new account gets the Parent role: only an admin can make someone
    /// a lecturer, and only an admin can link a parent to their children.
    /// </summary>
    [HttpPost("register")]
    [AllowAnonymous]
    [EnableRateLimiting(RateLimitPolicy)]
    [ProducesResponseType(typeof(UserResponse), StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<UserResponse>> Register(RegisterRequest request)
    {
        var email = request.Email.Trim().ToLowerInvariant();
        if (await _db.Users.AnyAsync(u => u.Email == email))
            return Problem(title: "E-mail already registered",
                           detail: "An account with this e-mail already exists.",
                           statusCode: StatusCodes.Status409Conflict);

        var user = new User { Email = email, Role = Roles.Parent, CreatedAt = DateTime.UtcNow };
        user.PasswordHash = _hasher.HashPassword(user, request.Password);
        _db.Users.Add(user);
        await _db.SaveChangesAsync();

        return CreatedAtAction(nameof(Me), null,
            new UserResponse(user.Id, user.Email, user.Role, user.CreatedAt, false, []));
    }

    /// <summary>
    /// Log in with e-mail and password. Returns an access token and a refresh token, or, when
    /// the user has 2FA on, a short-lived twoFactorToken for POST /api/auth/login/2fa.
    /// </summary>
    [HttpPost("login")]
    [AllowAnonymous]
    [EnableRateLimiting(RateLimitPolicy)]
    [ProducesResponseType(typeof(TokenResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(TwoFactorRequiredResponse), StatusCodes.Status202Accepted)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status429TooManyRequests)]
    public async Task<IActionResult> Login(LoginRequest request)
    {
        var email = request.Email.Trim().ToLowerInvariant();
        var user = await _db.Users.FirstOrDefaultAsync(u => u.Email == email);

        // The same answer for "no such user" and "wrong password", so e-mails cannot be probed.
        var result = user is null
            ? PasswordVerificationResult.Failed
            : _hasher.VerifyHashedPassword(user, user.PasswordHash, request.Password);
        if (user is null || result == PasswordVerificationResult.Failed)
            return Problem(title: "Invalid credentials",
                           detail: "The e-mail or password is incorrect.",
                           statusCode: StatusCodes.Status401Unauthorized);

        if (result == PasswordVerificationResult.SuccessRehashNeeded)
            user.PasswordHash = _hasher.HashPassword(user, request.Password);

        if (user.TwoFactorEnabled)
        {
            // The password was right, but no tokens until the code from the app is checked.
            await _db.SaveChangesAsync();
            var (twoFactorToken, expiresAt) = _tokens.CreateTwoFactorToken(user, _twoFactor.Options.LoginTokenMinutes);
            return StatusCode(StatusCodes.Status202Accepted, new TwoFactorRequiredResponse(twoFactorToken, expiresAt));
        }

        var response = IssueTokens(user, Guid.NewGuid());
        await _db.SaveChangesAsync();
        return Ok(response);
    }

    /// <summary>
    /// Second login step for users with 2FA: the twoFactorToken from login plus the 6-digit code
    /// from the authenticator app. After 5 wrong codes 2FA login is locked for 5 minutes.
    /// </summary>
    [HttpPost("login/2fa")]
    [AllowAnonymous]
    [EnableRateLimiting(RateLimitPolicy)]
    [ProducesResponseType(typeof(TokenResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status429TooManyRequests)]
    public async Task<ActionResult<TokenResponse>> LoginTwoFactor(TwoFactorLoginRequest request)
    {
        var userId = await _tokens.ValidateTwoFactorToken(request.TwoFactorToken);
        var user = userId is null ? null : await _db.Users.FindAsync(userId.Value);
        if (user is null || !user.TwoFactorEnabled)
            return Problem(title: "Invalid two-factor token",
                           detail: "The two-factor token is invalid or expired. Log in again.",
                           statusCode: StatusCodes.Status401Unauthorized);

        var check = _twoFactor.Verify(user, request.Code);
        await _db.SaveChangesAsync(); // keep the failed-attempt counter even on failure
        if (check == TwoFactorCheck.LockedOut) return LockedOut(user);
        if (check == TwoFactorCheck.Invalid) return InvalidCode();

        var response = IssueTokens(user, Guid.NewGuid());
        await _db.SaveChangesAsync();
        return Ok(response);
    }

    /// <summary>
    /// Start turning on 2FA: creates a new secret and returns it with a QR code for Google
    /// Authenticator (or any TOTP app). 2FA is on only after POST /api/auth/2fa/enable.
    /// </summary>
    [HttpPost("2fa/setup")]
    [Authorize]
    [ProducesResponseType(typeof(TwoFactorSetupResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<TwoFactorSetupResponse>> SetupTwoFactor()
    {
        var user = await _db.Users.FindAsync(User.GetUserId());
        if (user is null) return Unauthorized();
        if (user.TwoFactorEnabled)
            return Problem(title: "Two-factor already enabled",
                           detail: "Disable two-factor authentication first to set up a new device.",
                           statusCode: StatusCodes.Status409Conflict);

        var secret = TwoFactorService.GenerateSecret();
        user.TwoFactorSecret = _twoFactor.Protect(secret);
        user.TwoFactorLastUsedStep = null;
        user.TwoFactorFailedCount = 0;
        user.TwoFactorLockoutEnd = null;
        await _db.SaveChangesAsync();

        var uri = _twoFactor.BuildOtpAuthUri(user.Email, secret);
        return Ok(new TwoFactorSetupResponse(secret, uri, TwoFactorService.QrCodeDataUri(uri)));
    }

    /// <summary>Finish turning on 2FA by sending the first code the app shows.</summary>
    [HttpPost("2fa/enable")]
    [Authorize]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    [ProducesResponseType(StatusCodes.Status422UnprocessableEntity)]
    [ProducesResponseType(StatusCodes.Status429TooManyRequests)]
    public async Task<IActionResult> EnableTwoFactor(TwoFactorCodeRequest request)
    {
        var user = await _db.Users.FindAsync(User.GetUserId());
        if (user is null) return Unauthorized();
        if (user.TwoFactorEnabled)
            return Problem(title: "Two-factor already enabled", detail: "Two-factor authentication is already on.",
                           statusCode: StatusCodes.Status409Conflict);
        if (user.TwoFactorSecret is null)
            return Problem(title: "Two-factor not set up", detail: "Call POST /api/auth/2fa/setup first.",
                           statusCode: StatusCodes.Status422UnprocessableEntity);

        var check = _twoFactor.Verify(user, request.Code);
        if (check == TwoFactorCheck.Valid) user.TwoFactorEnabled = true;
        await _db.SaveChangesAsync();
        if (check == TwoFactorCheck.LockedOut) return LockedOut(user);
        if (check == TwoFactorCheck.Invalid)
            return Problem(title: "Invalid code",
                           detail: "The code does not match. Check that the phone's time is correct and try a new code.",
                           statusCode: StatusCodes.Status422UnprocessableEntity);
        return NoContent();
    }

    /// <summary>Turn off 2FA. Needs a current code, so a stolen access token alone cannot do it.</summary>
    [HttpPost("2fa/disable")]
    [Authorize]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    [ProducesResponseType(StatusCodes.Status422UnprocessableEntity)]
    [ProducesResponseType(StatusCodes.Status429TooManyRequests)]
    public async Task<IActionResult> DisableTwoFactor(TwoFactorCodeRequest request)
    {
        var user = await _db.Users.FindAsync(User.GetUserId());
        if (user is null) return Unauthorized();
        if (!user.TwoFactorEnabled)
            return Problem(title: "Two-factor not enabled", detail: "Two-factor authentication is already off.",
                           statusCode: StatusCodes.Status409Conflict);

        var check = _twoFactor.Verify(user, request.Code);
        if (check == TwoFactorCheck.Valid) TwoFactorService.Reset(user);
        await _db.SaveChangesAsync();
        if (check == TwoFactorCheck.LockedOut) return LockedOut(user);
        if (check == TwoFactorCheck.Invalid)
            return Problem(title: "Invalid code", detail: "The two-factor code is wrong, expired or was already used.",
                           statusCode: StatusCodes.Status422UnprocessableEntity);
        return NoContent();
    }

    /// <summary>
    /// Exchange a refresh token for a new access token and a new refresh token (rotation).
    /// The old refresh token stops working. If an already used token is presented again, it was
    /// probably stolen, so the whole session is revoked.
    /// </summary>
    [HttpPost("refresh")]
    [AllowAnonymous]
    [EnableRateLimiting(RateLimitPolicy)]
    [ProducesResponseType(typeof(TokenResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<ActionResult<TokenResponse>> Refresh(RefreshRequest request)
    {
        var hash = TokenService.Hash(request.RefreshToken);
        var stored = await _db.RefreshTokens
            .Include(t => t.User)
            .FirstOrDefaultAsync(t => t.TokenHash == hash);
        if (stored is null) return InvalidRefreshToken();

        if (stored.ReplacedAt is not null && stored.RevokedAt is null)
        {
            // Reuse of a rotated token: revoke every token of this session.
            await RevokeSession(stored.SessionId);
            await _db.SaveChangesAsync();
            return InvalidRefreshToken();
        }
        if (stored.RevokedAt is not null || stored.ReplacedAt is not null || stored.ExpiresAt <= DateTime.UtcNow)
            return InvalidRefreshToken();

        stored.ReplacedAt = DateTime.UtcNow;
        var response = IssueTokens(stored.User, stored.SessionId);
        await _db.SaveChangesAsync();
        return Ok(response);
    }

    /// <summary>
    /// Log out: revokes the current session. Its refresh tokens stop working at once, and so do
    /// access tokens issued for it (they are checked against the session on every request).
    /// </summary>
    [HttpPost("logout")]
    [Authorize]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> Logout()
    {
        var sessionId = User.GetSessionId();
        if (sessionId is not null) await RevokeSession(sessionId.Value);
        await _db.SaveChangesAsync();
        return NoContent();
    }

    /// <summary>Log out everywhere: revokes all sessions of the current user.</summary>
    [HttpPost("logout-all")]
    [Authorize]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> LogoutAll()
    {
        var userId = User.GetUserId();
        var now = DateTime.UtcNow;
        await _db.RefreshTokens
            .Where(t => t.UserId == userId && t.RevokedAt == null)
            .ExecuteUpdateAsync(s => s.SetProperty(t => t.RevokedAt, now));
        return NoContent();
    }

    /// <summary>The logged-in user's account. For a parent it also lists their children.</summary>
    [HttpGet("me")]
    [Authorize]
    [ProducesResponseType(typeof(UserResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<ActionResult<UserResponse>> Me()
    {
        var userId = User.GetUserId();
        var user = await _db.Users.AsNoTracking().FirstOrDefaultAsync(u => u.Id == userId);
        if (user is null) return Unauthorized();

        return Ok(new UserResponse(user.Id, user.Email, user.Role, user.CreatedAt, user.TwoFactorEnabled,
            await ChildLinks.ForParent(_db, Url, userId)));
    }

    private TokenResponse IssueTokens(User user, Guid sessionId)
    {
        var (accessToken, accessExpiresAt) = _tokens.CreateAccessToken(user, sessionId);
        var (refreshToken, refreshExpiresAt) = _tokens.CreateRefreshToken();
        _db.RefreshTokens.Add(new RefreshToken
        {
            UserId = user.Id,
            SessionId = sessionId,
            TokenHash = TokenService.Hash(refreshToken),
            CreatedAt = DateTime.UtcNow,
            ExpiresAt = refreshExpiresAt
        });
        return new TokenResponse(accessToken, accessExpiresAt, refreshToken, refreshExpiresAt);
    }

    private Task RevokeSession(Guid sessionId)
    {
        var now = DateTime.UtcNow;
        return _db.RefreshTokens
            .Where(t => t.SessionId == sessionId && t.RevokedAt == null)
            .ExecuteUpdateAsync(s => s.SetProperty(t => t.RevokedAt, now));
    }
}
