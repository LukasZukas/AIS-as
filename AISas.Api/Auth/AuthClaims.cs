using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using AISas.Api.tables;

namespace AISas.Api.Auth;

/// <summary>Claim names used in the access token and helpers to read them.</summary>
public static class AuthClaims
{
    public const string Role = "role";

    public static int GetUserId(this ClaimsPrincipal user) =>
        int.Parse(user.FindFirstValue(JwtRegisteredClaimNames.Sub)
            ?? throw new InvalidOperationException("The token has no sub claim."));

    public static Guid? GetSessionId(this ClaimsPrincipal user) =>
        Guid.TryParse(user.FindFirstValue(JwtRegisteredClaimNames.Sid), out var id) ? id : null;

    public static bool IsAdmin(this ClaimsPrincipal user) => user.IsInRole(Roles.Admin);
    public static bool IsLecturer(this ClaimsPrincipal user) => user.IsInRole(Roles.Lecturer);
    public static bool IsParent(this ClaimsPrincipal user) => user.IsInRole(Roles.Parent);
}
