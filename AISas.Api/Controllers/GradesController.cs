using AisAs.Api.Data;
using AISas.Api.Auth;
using AISas.Api.Dtos;
using AISas.Api.tables;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace AISas.Api.Controllers;

/// <summary>
/// Grades of one student in one module. Admins and the module's lecturer may read and change
/// them; a parent may only read their own children's grades.
/// </summary>
[ApiController]
[Route("api/modules/{moduleId:int}/students/{studentId:int}/grades")]
[Authorize]
public class GradesController : ControllerBase
{
    private const int MinGrade = 1;
    private const int MaxGrade = 10;

    private readonly AppDbContext _db;
    private readonly AccessService _access;

    public GradesController(AppDbContext db, AccessService access)
    {
        _db = db;
        _access = access;
    }

    private GradeResponse ToResponse(Grade g, int moduleId, int studentId, bool canManage)
    {
        var values = new { moduleId, studentId, gradeId = g.Id };
        var links = new List<ApiLink>
        {
            HypermediaLinks.Action(Url, "self", nameof(Get), "Grades", values),
            HypermediaLinks.Action(Url, "student", nameof(StudentsController.Get), "Students", new { moduleId, studentId }),
            HypermediaLinks.Action(Url, "module", nameof(ModulesController.Get), "Modules", new { moduleId })
        };
        if (canManage)
        {
            links.Add(HypermediaLinks.Action(Url, "update", nameof(Update), "Grades", values, "PUT"));
            links.Add(HypermediaLinks.Action(Url, "delete", nameof(Delete), "Grades", values, "DELETE"));
        }
        return new(g.Id, g.Value, g.Date, g.Comment, moduleId, studentId, g.CreatedByUserId, links);
    }

    private ObjectResult NotYourModule(int moduleId) =>
        Problem(title: "Forbidden",
                detail: $"Only an admin or the lecturer of module {moduleId} may change grades.",
                statusCode: StatusCodes.Status403Forbidden);

    private ObjectResult NotYourGrades() =>
        Problem(title: "Forbidden",
                detail: "You may only view the grades of your own children.",
                statusCode: StatusCodes.Status403Forbidden);

    // Grades hang off the enrollment, so the student must be enrolled in the module.
    private Task<Enrollment?> FindEnrollment(
        int moduleId, int studentId, CancellationToken cancellationToken = default) =>
        _db.Enrollments.FirstOrDefaultAsync(
            e => e.ModuleId == moduleId && e.StudentId == studentId, cancellationToken);

    private ObjectResult EnrollmentNotFound(int moduleId, int studentId) =>
        Problem(title: "Enrollment not found",
                detail: $"Student {studentId} is not enrolled in module {moduleId}.",
                statusCode: StatusCodes.Status404NotFound);

    private ObjectResult GradeNotFound(int gradeId) =>
        Problem(title: "Grade not found",
                detail: $"Grade {gradeId} does not exist for this student in this module.",
                statusCode: StatusCodes.Status404NotFound);

    private ObjectResult InvalidGradeValue(int value) =>
        Problem(title: "Invalid grade value",
                detail: $"A grade must be between {MinGrade} and {MaxGrade}, but was {value}.",
                statusCode: StatusCodes.Status422UnprocessableEntity);

    /// <summary>List a student's grades, optionally filtered by value and date range.</summary>
    [HttpGet]
    [ProducesResponseType(typeof(PagedResponse<GradeResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<PagedResponse<GradeResponse>>> GetAll(
        int moduleId, int studentId, [FromQuery] PaginationQuery pagination,
        [FromQuery] GradeFilter filter, CancellationToken cancellationToken)
    {
        if (filter.DateFrom > filter.DateTo)
            return BadRequest(new ProblemDetails
            {
                Title = "Invalid date range",
                Detail = "dateFrom must not be later than dateTo.",
                Status = StatusCodes.Status400BadRequest
            });

        var enrollment = await FindEnrollment(moduleId, studentId, cancellationToken);
        if (enrollment is null) return EnrollmentNotFound(moduleId, studentId);

        var canManage = await _access.CanManageModule(User, moduleId, cancellationToken);
        if (!canManage && !await _access.IsParentOf(User, studentId, cancellationToken))
            return NotYourGrades();

        if (!pagination.TryGetOffset(out var offset))
            return BadRequest(new ProblemDetails
            {
                Title = "Invalid pagination parameters",
                Detail = "The requested page offset is too large.",
                Status = StatusCodes.Status400BadRequest
            });

        var query = _db.Grades
            .AsNoTracking()
            .Where(g => g.EnrollmentId == enrollment.Id);
        if (filter.Value.HasValue)
            query = query.Where(g => g.Value == filter.Value.Value);
        if (filter.DateFrom.HasValue)
        {
            var from = filter.DateFrom.Value.ToDateTime(TimeOnly.MinValue);
            query = query.Where(g => g.Date >= from);
        }
        if (filter.DateTo.HasValue && filter.DateTo.Value < DateOnly.MaxValue)
        {
            var until = filter.DateTo.Value.AddDays(1).ToDateTime(TimeOnly.MinValue);
            query = query.Where(g => g.Date < until);
        }

        var totalCount = await query.CountAsync(cancellationToken);
        var grades = await query
            .OrderBy(g => g.Date).ThenBy(g => g.Id)
            .Skip(offset)
            .Take(pagination.PageSize)
            .ToListAsync(cancellationToken);

        var totalPages = pagination.GetTotalPages(totalCount);
        var links = HypermediaLinks.Page(Url, Request, "Grades", new { moduleId, studentId }, pagination, totalPages);
        if (!canManage) links = links.Where(l => l.Rel != "create").ToList();
        return Ok(new PagedResponse<GradeResponse>(
            grades.Select(g => ToResponse(g, moduleId, studentId, canManage)).ToArray(),
            pagination.Page,
            pagination.PageSize,
            totalCount,
            totalPages,
            links));
    }

    /// <summary>Get one grade.</summary>
    [HttpGet("{gradeId:int}")]
    [ProducesResponseType(typeof(GradeResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<GradeResponse>> Get(int moduleId, int studentId, int gradeId)
    {
        var enrollment = await FindEnrollment(moduleId, studentId);
        if (enrollment is null) return EnrollmentNotFound(moduleId, studentId);

        var grade = await _db.Grades
            .AsNoTracking()
            .FirstOrDefaultAsync(g => g.Id == gradeId && g.EnrollmentId == enrollment.Id);
        if (grade is null) return GradeNotFound(gradeId);

        var canManage = await _access.CanManageModule(User, moduleId);
        if (!canManage && !await _access.IsParentOf(User, studentId)) return NotYourGrades();

        return Ok(ToResponse(grade, moduleId, studentId, canManage));
    }

    /// <summary>Add a grade for a student in a module.</summary>
    [HttpPost]
    [Authorize(Roles = Roles.Admin + "," + Roles.Lecturer)]
    [ProducesResponseType(typeof(GradeResponse), StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status422UnprocessableEntity)]
    public async Task<ActionResult<GradeResponse>> Create(int moduleId, int studentId, GradeRequest request)
    {
        var enrollment = await FindEnrollment(moduleId, studentId);
        if (enrollment is null) return EnrollmentNotFound(moduleId, studentId);
        if (!await _access.CanManageModule(User, moduleId)) return NotYourModule(moduleId);

        var value = request.Value!.Value; // [Required] guarantees it is set
        if (value is < MinGrade or > MaxGrade) return InvalidGradeValue(value);

        var grade = new Grade
        {
            EnrollmentId = enrollment.Id,
            Value = value,
            Date = request.Date ?? DateTime.UtcNow,
            Comment = request.Comment,
            CreatedByUserId = User.GetUserId()
        };
        _db.Grades.Add(grade);
        await _db.SaveChangesAsync();

        return CreatedAtAction(nameof(Get),
            new { moduleId, studentId, gradeId = grade.Id },
            ToResponse(grade, moduleId, studentId, true));
    }

    /// <summary>Update a grade.</summary>
    [HttpPut("{gradeId:int}")]
    [Authorize(Roles = Roles.Admin + "," + Roles.Lecturer)]
    [ProducesResponseType(typeof(GradeResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status422UnprocessableEntity)]
    public async Task<ActionResult<GradeResponse>> Update(
        int moduleId, int studentId, int gradeId, GradeRequest request)
    {
        var enrollment = await FindEnrollment(moduleId, studentId);
        if (enrollment is null) return EnrollmentNotFound(moduleId, studentId);

        var grade = await _db.Grades
            .FirstOrDefaultAsync(g => g.Id == gradeId && g.EnrollmentId == enrollment.Id);
        if (grade is null) return GradeNotFound(gradeId);
        if (!await _access.CanManageModule(User, moduleId)) return NotYourModule(moduleId);

        var value = request.Value!.Value; // [Required] guarantees it is set
        if (value is < MinGrade or > MaxGrade) return InvalidGradeValue(value);

        grade.Value = value;
        grade.Date = request.Date ?? grade.Date;
        grade.Comment = request.Comment;
        grade.CreatedByUserId = User.GetUserId();
        await _db.SaveChangesAsync();

        return Ok(ToResponse(grade, moduleId, studentId, true));
    }

    /// <summary>Delete a grade.</summary>
    [HttpDelete("{gradeId:int}")]
    [Authorize(Roles = Roles.Admin + "," + Roles.Lecturer)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Delete(int moduleId, int studentId, int gradeId)
    {
        var enrollment = await FindEnrollment(moduleId, studentId);
        if (enrollment is null) return EnrollmentNotFound(moduleId, studentId);

        var grade = await _db.Grades
            .FirstOrDefaultAsync(g => g.Id == gradeId && g.EnrollmentId == enrollment.Id);
        if (grade is null) return GradeNotFound(gradeId);
        if (!await _access.CanManageModule(User, moduleId)) return NotYourModule(moduleId);

        _db.Grades.Remove(grade);
        await _db.SaveChangesAsync();

        return NoContent();
    }
}
