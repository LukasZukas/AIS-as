using AisAs.Api.Data;
using AISas.Api.Dtos;
using AISas.Api.tables;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace AISas.Api.Controllers;

/// <summary>Grades of one student in one module.</summary>
[ApiController]
[Route("api/modules/{moduleId:int}/students/{studentId:int}/grades")]
public class GradesController : ControllerBase
{
    private const int MinGrade = 1;
    private const int MaxGrade = 10;

    private readonly AppDbContext _db;

    public GradesController(AppDbContext db) => _db = db;

    private GradeResponse ToResponse(Grade g, int moduleId, int studentId)
    {
        var values = new { moduleId, studentId, gradeId = g.Id };
        return new(g.Id, g.Value, g.Date, g.Comment, moduleId, studentId,
        [
            HypermediaLinks.Action(Url, "self", nameof(Get), "Grades", values),
            HypermediaLinks.Action(Url, "student", nameof(StudentsController.Get), "Students", new { moduleId, studentId }),
            HypermediaLinks.Action(Url, "module", nameof(ModulesController.Get), "Modules", new { moduleId }),
            HypermediaLinks.Action(Url, "update", nameof(Update), "Grades", values, "PUT"),
            HypermediaLinks.Action(Url, "delete", nameof(Delete), "Grades", values, "DELETE")
        ]);
    }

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
        return Ok(new PagedResponse<GradeResponse>(
            grades.Select(g => ToResponse(g, moduleId, studentId)).ToArray(),
            pagination.Page,
            pagination.PageSize,
            totalCount,
            totalPages,
            HypermediaLinks.Page(Url, Request, "Grades", new { moduleId, studentId }, pagination, totalPages)));
    }

    /// <summary>Get one grade.</summary>
    [HttpGet("{gradeId:int}")]
    [ProducesResponseType(typeof(GradeResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<GradeResponse>> Get(int moduleId, int studentId, int gradeId)
    {
        var enrollment = await FindEnrollment(moduleId, studentId);
        if (enrollment is null) return EnrollmentNotFound(moduleId, studentId);

        var grade = await _db.Grades
            .AsNoTracking()
            .FirstOrDefaultAsync(g => g.Id == gradeId && g.EnrollmentId == enrollment.Id);
        if (grade is null) return GradeNotFound(gradeId);

        return Ok(ToResponse(grade, moduleId, studentId));
    }

    /// <summary>Add a grade for a student in a module.</summary>
    [HttpPost]
    [ProducesResponseType(typeof(GradeResponse), StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status422UnprocessableEntity)]
    public async Task<ActionResult<GradeResponse>> Create(int moduleId, int studentId, GradeRequest request)
    {
        var enrollment = await FindEnrollment(moduleId, studentId);
        if (enrollment is null) return EnrollmentNotFound(moduleId, studentId);

        var value = request.Value!.Value; // [Required] guarantees it is set
        if (value is < MinGrade or > MaxGrade) return InvalidGradeValue(value);

        var grade = new Grade
        {
            EnrollmentId = enrollment.Id,
            Value = value,
            Date = request.Date ?? DateTime.UtcNow,
            Comment = request.Comment
        };
        _db.Grades.Add(grade);
        await _db.SaveChangesAsync();

        return CreatedAtAction(nameof(Get),
            new { moduleId, studentId, gradeId = grade.Id },
            ToResponse(grade, moduleId, studentId));
    }

    /// <summary>Update a grade.</summary>
    [HttpPut("{gradeId:int}")]
    [ProducesResponseType(typeof(GradeResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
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

        var value = request.Value!.Value; // [Required] guarantees it is set
        if (value is < MinGrade or > MaxGrade) return InvalidGradeValue(value);

        grade.Value = value;
        grade.Date = request.Date ?? grade.Date;
        grade.Comment = request.Comment;
        await _db.SaveChangesAsync();

        return Ok(ToResponse(grade, moduleId, studentId));
    }

    /// <summary>Delete a grade.</summary>
    [HttpDelete("{gradeId:int}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Delete(int moduleId, int studentId, int gradeId)
    {
        var enrollment = await FindEnrollment(moduleId, studentId);
        if (enrollment is null) return EnrollmentNotFound(moduleId, studentId);

        var grade = await _db.Grades
            .FirstOrDefaultAsync(g => g.Id == gradeId && g.EnrollmentId == enrollment.Id);
        if (grade is null) return GradeNotFound(gradeId);

        _db.Grades.Remove(grade);
        await _db.SaveChangesAsync();

        return NoContent();
    }
}
