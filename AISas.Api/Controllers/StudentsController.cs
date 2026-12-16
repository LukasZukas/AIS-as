using AisAs.Api.Data;
using AISas.Api.Auth;
using AISas.Api.Dtos;
using AISas.Api.tables;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace AISas.Api.Controllers;

/// <summary>
/// Students of a module. A student belongs to a module through an Enrollment.
/// Admins and the module's lecturer see and manage all students of the module;
/// a parent sees only their own children.
/// </summary>
[ApiController]
[Route("api/modules/{moduleId:int}/students")]
[Authorize]
public class StudentsController : ControllerBase
{
    private readonly AppDbContext _db;
    private readonly AccessService _access;

    public StudentsController(AppDbContext db, AccessService access)
    {
        _db = db;
        _access = access;
    }

    private StudentResponse ToResponse(Student s, int moduleId, bool canManage)
    {
        var values = new { moduleId, studentId = s.Id };
        var links = new List<ApiLink>
        {
            HypermediaLinks.Action(Url, "self", nameof(Get), "Students", values),
            HypermediaLinks.Action(Url, "module", nameof(ModulesController.Get), "Modules", new { moduleId }),
            HypermediaLinks.Action(Url, "grades", nameof(GradesController.GetAll), "Grades", values)
        };
        if (User.IsAdmin() || User.IsParent())
            links.Add(HypermediaLinks.Action(Url, "summary", nameof(StudentSummaryController.Get), "StudentSummary", new { studentId = s.Id }));
        if (canManage)
        {
            links.Add(HypermediaLinks.Action(Url, "update", nameof(Update), "Students", values, "PUT"));
            links.Add(HypermediaLinks.Action(Url, "remove-from-module", nameof(Delete), "Students", values, "DELETE"));
        }
        return new(s.Id, s.FirstName, s.LastName, s.Email, links);
    }

    private ObjectResult NotYourModule(int moduleId) =>
        Problem(title: "Forbidden",
                detail: $"Only an admin or the lecturer of module {moduleId} may do this.",
                statusCode: StatusCodes.Status403Forbidden);

    private ObjectResult NotYourRecord() =>
        Problem(title: "Forbidden",
                detail: "You may only view your own children.",
                statusCode: StatusCodes.Status403Forbidden);

    private Task<bool> ModuleExists(int moduleId, CancellationToken cancellationToken = default) =>
        _db.Modules.AnyAsync(m => m.Id == moduleId, cancellationToken);

    private Task<Student?> FindStudentInModule(int moduleId, int studentId) =>
        _db.Students.FirstOrDefaultAsync(s =>
            s.Id == studentId && s.Enrollments.Any(e => e.ModuleId == moduleId));

    private ObjectResult ModuleNotFound(int moduleId) =>
        Problem(title: "Module not found",
                detail: $"Module {moduleId} does not exist.",
                statusCode: StatusCodes.Status404NotFound);

    private ObjectResult StudentNotFound(int moduleId, int studentId) =>
        Problem(title: "Student not found in module",
                detail: $"Student {studentId} is not enrolled in module {moduleId}.",
                statusCode: StatusCodes.Status404NotFound);

    /// <summary>List a module's students, optionally filtered by name and email.</summary>
    [HttpGet]
    [ProducesResponseType(typeof(PagedResponse<StudentResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<PagedResponse<StudentResponse>>> GetAll(
        int moduleId, [FromQuery] PaginationQuery pagination, [FromQuery] StudentFilter filter,
        CancellationToken cancellationToken)
    {
        if (!await ModuleExists(moduleId, cancellationToken)) return ModuleNotFound(moduleId);

        // Managers see every student; a parent sees only their children, and only in modules
        // one of their children attends (same rule as GET /api/modules/{id}); anyone else is refused.
        var canManage = await _access.CanManageModule(User, moduleId, cancellationToken);
        if (!canManage && !(User.IsParent() && await _access.CanViewModule(User, moduleId, cancellationToken)))
            return NotYourModule(moduleId);

        if (!pagination.TryGetOffset(out var offset))
            return BadRequest(new ProblemDetails
            {
                Title = "Invalid pagination parameters",
                Detail = "The requested page offset is too large.",
                Status = StatusCodes.Status400BadRequest
            });

        var query = _db.Students
            .AsNoTracking()
            .Where(s => s.Enrollments.Any(e => e.ModuleId == moduleId));
        if (!canManage)
        {
            var userId = User.GetUserId();
            query = query.Where(s => s.Parents.Any(p => p.ParentUserId == userId));
        }
        if (!string.IsNullOrWhiteSpace(filter.FirstName))
            query = query.Where(s => s.FirstName.Contains(filter.FirstName));
        if (!string.IsNullOrWhiteSpace(filter.LastName))
            query = query.Where(s => s.LastName.Contains(filter.LastName));
        if (!string.IsNullOrWhiteSpace(filter.Email))
            query = query.Where(s => s.Email.Contains(filter.Email));

        var totalCount = await query.CountAsync(cancellationToken);
        var students = await query
            .OrderBy(s => s.LastName).ThenBy(s => s.FirstName).ThenBy(s => s.Id)
            .Skip(offset)
            .Take(pagination.PageSize)
            .ToListAsync(cancellationToken);

        var totalPages = pagination.GetTotalPages(totalCount);
        var links = HypermediaLinks.Page(Url, Request, "Students", new { moduleId }, pagination, totalPages);
        if (!canManage) links = links.Where(l => l.Rel != "create").ToList();
        return Ok(new PagedResponse<StudentResponse>(
            students.Select(s => ToResponse(s, moduleId, canManage)).ToArray(),
            pagination.Page,
            pagination.PageSize,
            totalCount,
            totalPages,
            links));
    }

    /// <summary>Get one student of a module.</summary>
    [HttpGet("{studentId:int}")]
    [ProducesResponseType(typeof(StudentResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<StudentResponse>> Get(int moduleId, int studentId)
    {
        if (!await ModuleExists(moduleId)) return ModuleNotFound(moduleId);

        var student = await FindStudentInModule(moduleId, studentId);
        if (student is null) return StudentNotFound(moduleId, studentId);

        var canManage = await _access.CanManageModule(User, moduleId);
        if (!canManage && !await _access.IsParentOf(User, studentId)) return NotYourRecord();

        return Ok(ToResponse(student, moduleId, canManage));
    }

    /// <summary>
    /// Add a student to a module. If a student with this e-mail already exists the existing
    /// record is enrolled, otherwise a new student is created.
    /// </summary>
    [HttpPost]
    [Authorize(Roles = Roles.Admin + "," + Roles.Lecturer)]
    [ProducesResponseType(typeof(StudentResponse), StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<StudentResponse>> Create(int moduleId, StudentRequest request)
    {
        var module = await _db.Modules.FindAsync(moduleId);
        if (module is null) return ModuleNotFound(moduleId);
        if (!await _access.CanManageModule(User, moduleId)) return NotYourModule(moduleId);

        var student = await _db.Students.FirstOrDefaultAsync(s => s.Email == request.Email);
        if (student is null)
        {
            student = new Student
            {
                FirstName = request.FirstName,
                LastName = request.LastName,
                Email = request.Email
            };
            _db.Students.Add(student);
        }
        else if (await _db.Enrollments.AnyAsync(e => e.ModuleId == moduleId && e.StudentId == student.Id))
        {
            return Problem(title: "Student already enrolled",
                           detail: $"Student {student.Id} is already enrolled in module {moduleId}.",
                           statusCode: StatusCodes.Status409Conflict);
        }

        _db.Enrollments.Add(new Enrollment { Module = module, Student = student });
        await _db.SaveChangesAsync();

        return CreatedAtAction(nameof(Get), new { moduleId, studentId = student.Id }, ToResponse(student, moduleId, true));
    }

    /// <summary>Update a student's name and e-mail.</summary>
    [HttpPut("{studentId:int}")]
    [Authorize(Roles = Roles.Admin + "," + Roles.Lecturer)]
    [ProducesResponseType(typeof(StudentResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<StudentResponse>> Update(int moduleId, int studentId, StudentRequest request)
    {
        if (!await ModuleExists(moduleId)) return ModuleNotFound(moduleId);

        var student = await FindStudentInModule(moduleId, studentId);
        if (student is null) return StudentNotFound(moduleId, studentId);
        if (!await _access.CanManageModule(User, moduleId)) return NotYourModule(moduleId);

        if (await _db.Students.AnyAsync(s => s.Email == request.Email && s.Id != studentId))
        {
            return Problem(title: "Duplicate e-mail",
                           detail: "Another student already uses this e-mail.",
                           statusCode: StatusCodes.Status409Conflict);
        }

        student.FirstName = request.FirstName;
        student.LastName = request.LastName;
        student.Email = request.Email;
        await _db.SaveChangesAsync();

        return Ok(ToResponse(student, moduleId, true));
    }

    /// <summary>
    /// Remove a student from a module. The enrollment and the student's grades in this module
    /// are deleted; the student record itself is kept.
    /// </summary>
    [HttpDelete("{studentId:int}")]
    [Authorize(Roles = Roles.Admin + "," + Roles.Lecturer)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Delete(int moduleId, int studentId)
    {
        if (!await ModuleExists(moduleId)) return ModuleNotFound(moduleId);

        var enrollment = await _db.Enrollments
            .FirstOrDefaultAsync(e => e.ModuleId == moduleId && e.StudentId == studentId);
        if (enrollment is null) return StudentNotFound(moduleId, studentId);
        if (!await _access.CanManageModule(User, moduleId)) return NotYourModule(moduleId);

        _db.Enrollments.Remove(enrollment);
        await _db.SaveChangesAsync();

        return NoContent();
    }
}
