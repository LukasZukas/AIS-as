using System.Security.Cryptography;
using System.Text;
using AISas.Api.tables;
using Microsoft.Extensions.Options;
using OtpNet;
using QRCoder;

namespace AISas.Api.Auth;

public enum TwoFactorCheck { Valid, Invalid, LockedOut }

/// <summary>
/// TOTP (RFC 6238) two-factor authentication: 6-digit codes that change every 30 seconds,
/// computed by the server and by the authenticator app from a shared secret.
/// </summary>
public class TwoFactorService
{
    private readonly TwoFactorOptions _options;
    private readonly byte[] _key;

    public TwoFactorService(IOptions<TwoFactorOptions> options)
    {
        _options = options.Value;
        _key = Convert.FromBase64String(_options.EncryptionKey);
        if (_key.Length != 32)
            throw new InvalidOperationException("TwoFactor:EncryptionKey must be base64 of exactly 32 bytes.");
    }

    public TwoFactorOptions Options => _options;

    /// <summary>A new random 160-bit secret in Base32, the format authenticator apps use.</summary>
    public static string GenerateSecret() => Base32Encoding.ToString(KeyGeneration.GenerateRandomKey(20));

    /// <summary>The otpauth:// link that the QR code contains.</summary>
    public string BuildOtpAuthUri(string email, string base32Secret) =>
        $"otpauth://totp/{Uri.EscapeDataString(_options.Issuer)}:{Uri.EscapeDataString(email)}" +
        $"?secret={base32Secret}&issuer={Uri.EscapeDataString(_options.Issuer)}&algorithm=SHA1&digits=6&period=30";

    /// <summary>The QR code as a PNG data URI: paste it into a browser or use it as an img src.</summary>
    public static string QrCodeDataUri(string text)
    {
        using var generator = new QRCodeGenerator();
        using var data = generator.CreateQrCode(text, QRCodeGenerator.ECCLevel.Q);
        var png = new PngByteQRCode(data).GetGraphic(8);
        return "data:image/png;base64," + Convert.ToBase64String(png);
    }

    /// <summary>
    /// Checks a code against the user's secret and updates the user's 2FA state
    /// (failed attempts, lockout, last used step). The caller saves the changes.
    /// </summary>
    public TwoFactorCheck Verify(User user, string code)
    {
        var now = DateTime.UtcNow;
        if (user.TwoFactorLockoutEnd > now) return TwoFactorCheck.LockedOut;
        if (user.TwoFactorSecret is null) return TwoFactorCheck.Invalid;

        var totp = new Totp(Base32Encoding.ToBytes(Unprotect(user.TwoFactorSecret)));
        // Accept the previous and next 30 s step too, to allow for clock drift.
        var matched = totp.VerifyTotp(now, code, out var step, new VerificationWindow(1, 1));

        // A code that was already used is rejected (replay protection).
        if (matched && (user.TwoFactorLastUsedStep is null || step > user.TwoFactorLastUsedStep))
        {
            user.TwoFactorLastUsedStep = step;
            user.TwoFactorFailedCount = 0;
            user.TwoFactorLockoutEnd = null;
            return TwoFactorCheck.Valid;
        }

        user.TwoFactorFailedCount++;
        if (user.TwoFactorFailedCount >= _options.MaxFailedAttempts)
        {
            user.TwoFactorFailedCount = 0;
            user.TwoFactorLockoutEnd = now.AddMinutes(_options.LockoutMinutes);
        }
        return TwoFactorCheck.Invalid;
    }

    /// <summary>Turns 2FA off and forgets the secret.</summary>
    public static void Reset(User user)
    {
        user.TwoFactorEnabled = false;
        user.TwoFactorSecret = null;
        user.TwoFactorLastUsedStep = null;
        user.TwoFactorFailedCount = 0;
        user.TwoFactorLockoutEnd = null;
    }

    /// <summary>Encrypts a secret with AES-GCM. Stored as base64(nonce | tag | ciphertext).</summary>
    public string Protect(string secret)
    {
        var plain = Encoding.UTF8.GetBytes(secret);
        var nonce = RandomNumberGenerator.GetBytes(AesGcm.NonceByteSizes.MaxSize);
        var tag = new byte[AesGcm.TagByteSizes.MaxSize];
        var cipher = new byte[plain.Length];
        using (var aes = new AesGcm(_key, tag.Length))
            aes.Encrypt(nonce, plain, cipher, tag);
        return Convert.ToBase64String([.. nonce, .. tag, .. cipher]);
    }

    public string Unprotect(string protectedSecret)
    {
        var bytes = Convert.FromBase64String(protectedSecret);
        var nonce = bytes[..AesGcm.NonceByteSizes.MaxSize];
        var tag = bytes[nonce.Length..(nonce.Length + AesGcm.TagByteSizes.MaxSize)];
        var cipher = bytes[(nonce.Length + tag.Length)..];
        var plain = new byte[cipher.Length];
        using (var aes = new AesGcm(_key, tag.Length))
            aes.Decrypt(nonce, cipher, tag, plain);
        return Encoding.UTF8.GetString(plain);
    }
}
