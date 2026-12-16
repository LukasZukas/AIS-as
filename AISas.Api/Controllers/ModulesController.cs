using System.Security.Claims;
using AisAs.Api.Data;
using AISas.Api.Auth;
using AISas.Api.Dtos;
using AISas.Api.tables;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace AISas.Api.Controllers;

/// <summary>
/// Create, read, update and delete modules. Lecturers create modules and manage the ones they
/// teach; admins manage all modules; a parent sees only the modules their children attend.
/// </summary>
[ApiController]
[Route("api/modules")]
[Authorize]
public class ModulesController : ControllerBase
{
    private readonly AppDbContext _db;
    private readonly AccessService _access;

    public ModulesController(AppDbContext db, AccessService access)
    {
        _db = db;
        _access = access;
    }

    // Admins manage every module, a lecturer only their own. Works on an already loaded module.
    private bool CanManage(Module m) =>
        User.IsAdmin() || (User.IsLecturer() && m.LecturerId == User.GetUserId());

    private ModuleResponse ToResponse(Module m)
    {
        var values = new { moduleId = m.Id };
        var links = new List<ApiLink>
        {
            HypermediaLinks.Action(Url, "self", nameof(Get), "Modules", values),
            HypermediaLinks.Action(Url, "students", nameof(StudentsController.GetAll), "Students", values)
        };
        // Only show actions the caller is allowed to perform.
        if (CanManage(m))
        {
            links.Add(HypermediaLinks.Action(Url, "gradebook", nameof(Gradebook), "Modules", values));
            links.Add(HypermediaLinks.Action(Url, "update", nameof(Update), "Modules", values, "PUT"));
            links.Add(HypermediaLinks.Action(Url, "delete", nameof(Delete), "Modules", values, "DELETE"));
        }
        return new(m.Id, m.Name, m.Code, m.Description, m.Credits, m.LecturerId, m.Lecturer?.Email, links);
    }

    private ObjectResult ModuleNotFound(int moduleId) =>
        Problem(title: "Module not found",
                detail: $"Module {moduleId} does not exist.",
                statusCode: StatusCodes.Status404NotFound);

    private ObjectResult DuplicateCode() =>
        Problem(title: "Duplicate module code",
                detail: "A module with this code already exists.",
                statusCode: StatusCodes.Status409Conflict);

    private ObjectResult Forbidden(string detail) =>
        Problem(title: "Forbidden", detail: detail, statusCode: StatusCodes.Status403Forbidden);

    // A module's lecturer must be an existing user with the Lecturer role.
    private async Task<ObjectResult?> ValidateLecturer(int? lecturerId)
    {
        if (lecturerId is null) return null;
        if (await _db.Users.AnyAsync(u => u.Id == lecturerId && u.Role == Roles.Lecturer)) return null;
        return Problem(title: "Invalid lecturer",
                       detail: $"User {lecturerId} does not exist or is not a lecturer.",
                       statusCode: StatusCodes.Status422UnprocessableEntity);
    }

    /// <summary>
    /// List modules, optionally filtered by name, code, credits and student.
    /// A parent only gets modules their children are enrolled in.
    /// </summary>
    [HttpGet]
    [ProducesResponseType(typeof(PagedResponse<ModuleResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<ActionResult<PagedResponse<ModuleResponse>>> GetAll(
        [FromQuery] PaginationQuery pagination, [FromQuery] ModuleFilter filter,
        CancellationToken cancellationToken)
    {
        if (!pagination.TryGetOffset(out var offset))
            return BadRequest(new ProblemDetails
            {
                Title = "Invalid pagination parameters",
                Detail = "The requested page offset is too large.",
                Status = StatusCodes.Status400BadRequest
            });

        if (filter.StudentId.HasValue && User.IsParent()
            && !await _access.IsParentOf(User, filter.StudentId.Value, cancellationToken))
            return Forbidden($"Student {filter.StudentId} is not your child.");

        var query = _db.Modules.AsNoTracking().Include(m => m.Lecturer).AsQueryable();
        if (User.IsParent())
        {
            var userId = User.GetUserId();
            query = query.Where(m => m.Enrollments.Any(e => e.Student.Parents.Any(p => p.ParentUserId == userId)));
        }
        if (!string.IsNullOrWhiteSpace(filter.Name))
            query = query.Where(m => m.Name.Contains(filter.Name));
        if (!string.IsNullOrWhiteSpace(filter.Code))
            query = query.Where(m => m.Code.Contains(filter.Code));
        if (filter.Credits.HasValue)
            query = query.Where(m => m.Credits == filter.Credits.Value);
        if (filter.StudentId.HasValue)
            query = query.Where(m => m.Enrollments.Any(e => e.StudentId == filter.StudentId.Value));

        var totalCount = await query.CountAsync(cancellationToken);
        var modules = await query
            .OrderBy(m => m.Id)
            .Skip(offset)
            .Take(pagination.PageSize)
            .ToListAsync(cancellationToken);

        var totalPages = pagination.GetTotalPages(totalCount);
        var links = HypermediaLinks.Page(Url, Request, "Modules", null, pagination, totalPages);
        if (User.IsParent()) links = links.Where(l => l.Rel != "create").ToList();
        return Ok(new PagedResponse<ModuleResponse>(
            modules.Select(ToResponse).ToArray(),
            pagination.Page,
            pagination.PageSize,
            totalCount,
            totalPages,
            links));
    }

    /// <summary>Get one module. A parent may only open modules their children attend.</summary>
    [HttpGet("{moduleId:int}")]
    [ProducesResponseType(typeof(ModuleResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<ModuleResponse>> Get(int moduleId)
    {
        var module = await _db.Modules.AsNoTracking().Include(m => m.Lecturer)
            .FirstOrDefaultAsync(m => m.Id == moduleId);
        if (module is null) return ModuleNotFound(moduleId);
        if (!await _access.CanViewModule(User, moduleId))
            return Forbidden("None of your children attend this module.");

        return Ok(ToResponse(module));
    }

    /// <summary>
    /// The module's gradebook: all enrolled students with their grades and averages.
    /// Admins and the module's lecturer only.
    /// </summary>
    [HttpGet("{moduleId:int}/gradebook")]
    [Authorize(Roles = Roles.Admin + "," + Roles.Lecturer)]
    [ProducesResponseType(typeof(GradebookResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<GradebookResponse>> Gradebook(int moduleId, CancellationToken cancellationToken)
    {
        var module = await _db.Modules.AsNoTracking()
            .Include(m => m.Lecturer)
            .Include(m => m.Enrollments).ThenInclude(e => e.Student)
            .Include(m => m.Enrollments).ThenInclude(e => e.Grades)
            .AsSplitQuery()
            .FirstOrDefaultAsync(m => m.Id == moduleId, cancellationToken);
        if (module is null) return ModuleNotFound(moduleId);
        if (!CanManage(module))
            return Forbidden($"Only an admin or the lecturer of module {moduleId} may view its gradebook.");

        var students = module.Enrollments
            .OrderBy(e => e.Student.LastName).ThenBy(e => e.Student.FirstName)
            .Select(e =>
            {
                var values = new { moduleId, studentId = e.StudentId };
                return new GradebookStudent(
                    e.StudentId, e.Student.FirstName, e.Student.LastName, e.Student.Email,
                    e.Grades.Count == 0 ? null : Math.Round(e.Grades.Average(g => g.Value), 2),
                    e.Grades.OrderBy(g => g.Date)
                        .Select(g => new GradebookGrade(g.Id, g.Value, g.Date, g.Comment)).ToList(),
                    [
                        HypermediaLinks.Action(Url, "student", nameof(StudentsController.Get), "Students", values),
                        HypermediaLinks.Action(Url, "grades", nameof(GradesController.GetAll), "Grades", values),
                        HypermediaLinks.Action(Url, "add-grade", nameof(GradesController.Create), "Grades", values, "POST")
                    ]);
            })
            .ToList();
        var allGrades = module.Enrollments.SelectMany(e => e.Grades).ToList();

        return Ok(new GradebookResponse(
            module.Id, module.Name, module.Code, module.Credits, module.Lecturer?.Email,
            students.Count, allGrades.Count,
            allGrades.Count == 0 ? null : Math.Round(allGrades.Average(g => g.Value), 2),
            students,
            [
                HypermediaLinks.Action(Url, "self", nameof(Gradebook), "Modules", new { moduleId }),
                HypermediaLinks.Action(Url, "module", nameof(Get), "Modules", new { moduleId }),
                HypermediaLinks.Action(Url, "add-student", nameof(StudentsController.Create), "Students", new { moduleId }, "POST")
            ]));
    }

    /// <summary>
    /// Create a module. A lecturer becomes the module's lecturer; an admin may choose the
    /// lecturer with lecturerId.
    /// </summary>
    [HttpPost]
    [Authorize(Roles = Roles.Admin + "," + Roles.Lecturer)]
    [ProducesResponseType(typeof(ModuleResponse), StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    [ProducesResponseType(StatusCodes.Status422UnprocessableEntity)]
    public async Task<ActionResult<ModuleResponse>> Create(ModuleRequest request)
    {
        if (await _db.Modules.AnyAsync(m => m.Code == request.Code))
            return DuplicateCode();

        var lecturerId = User.IsAdmin() ? request.LecturerId : User.GetUserId();
        if (await ValidateLecturer(lecturerId) is { } invalidLecturer)
            return invalidLecturer;

        var module = new Module
        {
            Name = request.Name,
            Code = request.Code,
            Description = request.Description,
            Credits = request.Credits,
            LecturerId = lecturerId
        };
        _db.Modules.Add(module);
        await _db.SaveChangesAsync();
        await _db.Entry(module).Reference(m => m.Lecturer).LoadAsync();

        return CreatedAtAction(nameof(Get), new { moduleId = module.Id }, ToResponse(module));
    }

    /// <summary>
    /// Update a module. Admins may update any module and change its lecturer; a lecturer may
    /// update only their own modules and cannot hand them over (lecturerId is ignored).
    /// </summary>
    [HttpPut("{moduleId:int}")]
    [Authorize(Roles = Roles.Admin + "," + Roles.Lecturer)]
    [ProducesResponseType(typeof(ModuleResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    [ProducesResponseType(StatusCodes.Status422UnprocessableEntity)]
    public async Task<ActionResult<ModuleResponse>> Update(int moduleId, ModuleRequest request)
    {
        var module = await _db.Modules.FindAsync(moduleId);
        if (module is null) return ModuleNotFound(moduleId);
        if (!CanManage(module))
            return Forbidden($"Only an admin or the lecturer of module {moduleId} may change it.");

        if (await _db.Modules.AnyAsync(m => m.Code == request.Code && m.Id != moduleId))
            return DuplicateCode();
        if (User.IsAdmin())
        {
            if (await ValidateLecturer(request.LecturerId) is { } invalidLecturer)
                return invalidLecturer;
            module.LecturerId = request.LecturerId;
        }

        module.Name = request.Name;
        module.Code = request.Code;
        module.Description = request.Description;
        module.Credits = request.Credits;
        await _db.SaveChangesAsync();
        await _db.Entry(module).Reference(m => m.Lecturer).LoadAsync();

        return Ok(ToResponse(module));
    }

    /// <summary>Delete a module together with its enrollments and grades.</summary>
    [HttpDelete("{moduleId:int}")]
    [Authorize(Roles = Roles.Admin + "," + Roles.Lecturer)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Delete(int moduleId)
    {
        var module = await _db.Modules.FindAsync(moduleId);
        if (module is null) return ModuleNotFound(moduleId);
        if (!CanManage(module))
            return Forbidden($"Only an admin or the lecturer of module {moduleId} may delete it.");

        _db.Modules.Remove(module);
        await _db.SaveChangesAsync();

        return NoContent();
    }
}
