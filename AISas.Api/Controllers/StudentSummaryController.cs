using AisAs.Api.Data;
using AISas.Api.Auth;
using AISas.Api.Dtos;
using AISas.Api.tables;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace AISas.Api.Controllers;

/// <summary>
/// A student's grade summary over all modules ("pažymių suvestinė").
/// Readable by admins and by the student's parents.
/// </summary>
[ApiController]
[Route("api/students/{studentId:int}/summary")]
[Authorize(Roles = Roles.Admin + "," + Roles.Parent)]
public class StudentSummaryController : ControllerBase
{
    private readonly AppDbContext _db;
    private readonly AccessService _access;

    public StudentSummaryController(AppDbContext db, AccessService access)
    {
        _db = db;
        _access = access;
    }

    /// <summary>Get the student's modules with grade counts, averages and last grades.</summary>
    [HttpGet]
    [ProducesResponseType(typeof(StudentSummaryResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<StudentSummaryResponse>> Get(int studentId, CancellationToken cancellationToken)
    {
        var student = await _db.Students.AsNoTracking()
            .Include(s => s.Enrollments).ThenInclude(e => e.Module).ThenInclude(m => m.Lecturer)
            .Include(s => s.Enrollments).ThenInclude(e => e.Grades)
            .AsSplitQuery()
            .FirstOrDefaultAsync(s => s.Id == studentId, cancellationToken);
        if (student is null)
            return Problem(title: "Student not found", detail: $"Student {studentId} does not exist.",
                           statusCode: StatusCodes.Status404NotFound);

        if (!User.IsAdmin() && !await _access.IsParentOf(User, studentId, cancellationToken))
            return Problem(title: "Forbidden", detail: "You may only view the summary of your own children.",
                           statusCode: StatusCodes.Status403Forbidden);

        var modules = student.Enrollments
            .OrderBy(e => e.Module.Code)
            .Select(e =>
            {
                var values = new { moduleId = e.ModuleId, studentId };
                var last = e.Grades.OrderByDescending(g => g.Date).ThenByDescending(g => g.Id).FirstOrDefault();
                return new ModuleGradeSummary(
                    e.ModuleId, e.Module.Code, e.Module.Name, e.Module.Credits, e.Module.Lecturer?.Email,
                    e.Grades.Count,
                    e.Grades.Count == 0 ? null : Math.Round(e.Grades.Average(g => g.Value), 2),
                    last is null ? null : new GradebookGrade(last.Id, last.Value, last.Date, last.Comment),
                    [
                        HypermediaLinks.Action(Url, "module", nameof(ModulesController.Get), "Modules", new { moduleId = e.ModuleId }),
                        HypermediaLinks.Action(Url, "grades", nameof(GradesController.GetAll), "Grades", values)
                    ]);
            })
            .ToList();

        var allGrades = student.Enrollments.SelectMany(e => e.Grades).ToList();
        // Weighted by credits over modules that already have grades.
        var graded = modules.Where(m => m.Average.HasValue).ToList();
        double? weighted = graded.Count == 0 ? null
            : Math.Round(graded.Sum(m => m.Average!.Value * m.Credits) / graded.Sum(m => m.Credits), 2);

        return Ok(new StudentSummaryResponse(
            student.Id, student.FirstName, student.LastName, student.Email,
            modules.Count, allGrades.Count,
            allGrades.Count == 0 ? null : Math.Round(allGrades.Average(g => g.Value), 2),
            weighted, modules,
            [
                HypermediaLinks.Action(Url, "self", nameof(Get), "StudentSummary", new { studentId }),
                new ApiLink("modules", (Url.Action(nameof(ModulesController.GetAll), "Modules") ?? "/api/modules") + $"?studentId={studentId}", "GET")
            ]));
    }
}
