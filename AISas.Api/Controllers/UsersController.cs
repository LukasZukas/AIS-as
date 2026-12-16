using AisAs.Api.Data;
using AISas.Api.Auth;
using AISas.Api.Dtos;
using AISas.Api.tables;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace AISas.Api.Controllers;

/// <summary>User administration: roles and parent-child links. Admins only.</summary>
[ApiController]
[Route("api/users")]
[Authorize(Roles = Roles.Admin)]
public class UsersController : ControllerBase
{
    private readonly AppDbContext _db;

    public UsersController(AppDbContext db) => _db = db;

    private ObjectResult UserNotFound(int userId) =>
        Problem(title: "User not found", detail: $"User {userId} does not exist.",
                statusCode: StatusCodes.Status404NotFound);

    /// <summary>List users, optionally only those with one role.</summary>
    [HttpGet]
    [ProducesResponseType(typeof(IReadOnlyList<UserResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<ActionResult<IReadOnlyList<UserResponse>>> GetAll([FromQuery] string? role)
    {
        var query = _db.Users.AsNoTracking();
        if (!string.IsNullOrWhiteSpace(role)) query = query.Where(u => u.Role == role);

        var users = await query.OrderBy(u => u.Id).ToListAsync();
        var result = new List<UserResponse>();
        foreach (var u in users)
            result.Add(new UserResponse(u.Id, u.Email, u.Role, u.CreatedAt, u.TwoFactorEnabled,
                u.Role == Roles.Parent ? await ChildLinks.ForParent(_db, Url, u.Id) : []));
        return Ok(result);
    }

    /// <summary>
    /// Change a user's role. The user's sessions are revoked, so the next token they get
    /// carries the new role.
    /// </summary>
    [HttpPut("{userId:int}/role")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status422UnprocessableEntity)]
    public async Task<IActionResult> ChangeRole(int userId, ChangeRoleRequest request)
    {
        var role = Roles.All.FirstOrDefault(r => r.Equals(request.Role, StringComparison.OrdinalIgnoreCase));
        if (role is null)
            return Problem(title: "Unknown role",
                           detail: $"Role must be one of: {string.Join(", ", Roles.All)}.",
                           statusCode: StatusCodes.Status422UnprocessableEntity);

        var user = await _db.Users.FindAsync(userId);
        if (user is null) return UserNotFound(userId);

        if (user.Id == User.GetUserId() && role != Roles.Admin)
            return Problem(title: "Cannot demote yourself",
                           detail: "An admin cannot remove their own admin role.",
                           statusCode: StatusCodes.Status422UnprocessableEntity);

        user.Role = role;
        await _db.SaveChangesAsync();

        var now = DateTime.UtcNow;
        await _db.RefreshTokens
            .Where(t => t.UserId == userId && t.RevokedAt == null)
            .ExecuteUpdateAsync(s => s.SetProperty(t => t.RevokedAt, now));
        return NoContent();
    }

    /// <summary>
    /// Turn off a user's 2FA, e.g. when they lost their phone. Their sessions are revoked;
    /// they log in with the password only and can set up 2FA again.
    /// </summary>
    [HttpDelete("{userId:int}/two-factor")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> ResetTwoFactor(int userId)
    {
        var user = await _db.Users.FindAsync(userId);
        if (user is null) return UserNotFound(userId);

        TwoFactorService.Reset(user);
        await _db.SaveChangesAsync();

        var now = DateTime.UtcNow;
        await _db.RefreshTokens
            .Where(t => t.UserId == userId && t.RevokedAt == null)
            .ExecuteUpdateAsync(s => s.SetProperty(t => t.RevokedAt, now));
        return NoContent();
    }

    /// <summary>List the students linked to a parent.</summary>
    [HttpGet("{userId:int}/children")]
    [ProducesResponseType(typeof(IReadOnlyList<ChildResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<IReadOnlyList<ChildResponse>>> GetChildren(int userId)
    {
        if (!await _db.Users.AnyAsync(u => u.Id == userId)) return UserNotFound(userId);
        return Ok(await ChildLinks.ForParent(_db, Url, userId));
    }

    /// <summary>Link a parent to a student, so the parent can view the student's modules and grades.</summary>
    [HttpPost("{userId:int}/children")]
    [ProducesResponseType(typeof(IReadOnlyList<ChildResponse>), StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    [ProducesResponseType(StatusCodes.Status422UnprocessableEntity)]
    public async Task<ActionResult<IReadOnlyList<ChildResponse>>> AddChild(int userId, LinkChildRequest request)
    {
        var user = await _db.Users.FindAsync(userId);
        if (user is null) return UserNotFound(userId);
        if (user.Role != Roles.Parent)
            return Problem(title: "Not a parent", detail: $"User {userId} does not have the Parent role.",
                           statusCode: StatusCodes.Status422UnprocessableEntity);

        var studentId = request.StudentId!.Value; // [Required] guarantees it is set
        if (!await _db.Students.AnyAsync(s => s.Id == studentId))
            return Problem(title: "Student not found", detail: $"Student {studentId} does not exist.",
                           statusCode: StatusCodes.Status422UnprocessableEntity);
        if (await _db.StudentParents.AnyAsync(sp => sp.ParentUserId == userId && sp.StudentId == studentId))
            return Problem(title: "Already linked", detail: $"Student {studentId} is already linked to user {userId}.",
                           statusCode: StatusCodes.Status409Conflict);

        _db.StudentParents.Add(new StudentParent { ParentUserId = userId, StudentId = studentId, CreatedAt = DateTime.UtcNow });
        await _db.SaveChangesAsync();

        return CreatedAtAction(nameof(GetChildren), new { userId }, await ChildLinks.ForParent(_db, Url, userId));
    }

    /// <summary>Remove the link between a parent and a student.</summary>
    [HttpDelete("{userId:int}/children/{studentId:int}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> RemoveChild(int userId, int studentId)
    {
        var link = await _db.StudentParents.FindAsync(studentId, userId);
        if (link is null)
            return Problem(title: "Link not found", detail: $"Student {studentId} is not linked to user {userId}.",
                           statusCode: StatusCodes.Status404NotFound);

        _db.StudentParents.Remove(link);
        await _db.SaveChangesAsync();
        return NoContent();
    }
}
