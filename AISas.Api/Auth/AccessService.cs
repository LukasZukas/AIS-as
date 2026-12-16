using System.Security.Claims;
using AisAs.Api.Data;
using Microsoft.EntityFrameworkCore;

namespace AISas.Api.Auth;

/// <summary>
/// Resource-based authorization: checks that go beyond the role. A role says what kind of user
/// someone is; these checks make sure they only touch data they are related to.
/// </summary>
public class AccessService
{
    private readonly AppDbContext _db;

    public AccessService(AppDbContext db) => _db = db;

    /// <summary>Admins manage every module; a lecturer only the modules they teach.</summary>
    public async Task<bool> CanManageModule(ClaimsPrincipal user, int moduleId, CancellationToken ct = default)
    {
        if (user.IsAdmin()) return true;
        if (!user.IsLecturer()) return false;
        var userId = user.GetUserId();
        return await _db.Modules.AnyAsync(m => m.Id == moduleId && m.LecturerId == userId, ct);
    }

    /// <summary>True if the user is a parent linked to this student.</summary>
    public async Task<bool> IsParentOf(ClaimsPrincipal user, int studentId, CancellationToken ct = default)
    {
        if (!user.IsParent()) return false;
        var userId = user.GetUserId();
        return await _db.StudentParents.AnyAsync(sp => sp.StudentId == studentId && sp.ParentUserId == userId, ct);
    }

    /// <summary>
    /// Module information: admins and lecturers see every module; a parent only the modules
    /// one of their children is enrolled in.
    /// </summary>
    public async Task<bool> CanViewModule(ClaimsPrincipal user, int moduleId, CancellationToken ct = default)
    {
        if (user.IsAdmin() || user.IsLecturer()) return true;
        if (!user.IsParent()) return false;
        var userId = user.GetUserId();
        return await _db.Enrollments.AnyAsync(e => e.ModuleId == moduleId
            && e.Student.Parents.Any(p => p.ParentUserId == userId), ct);
    }

    /// <summary>A student's data in a module: managers of the module, or the student's parent.</summary>
    public async Task<bool> CanViewStudent(ClaimsPrincipal user, int moduleId, int studentId, CancellationToken ct = default) =>
        await CanManageModule(user, moduleId, ct) || await IsParentOf(user, studentId, ct);
}
