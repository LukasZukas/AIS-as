using System.ComponentModel.DataAnnotations;

namespace AISas.Api.Dtos;

/// <summary>Request body for adding a student to a module or updating a student.</summary>
public class StudentRequest
{
    [Required, MaxLength(100)]
    public string FirstName { get; set; } = "";

    [Required, MaxLength(100)]
    public string LastName { get; set; } = "";

    [Required, EmailAddress, MaxLength(200)]
    public string Email { get; set; } = "";
}

/// <summary>A student as returned by the API.</summary>
public sealed record StudentResponse(
    int Id, string FirstName, string LastName, string Email, IReadOnlyList<ApiLink> Links);

/// <summary>
/// A student's grade summary across all their modules. Built from Student, Enrollment,
/// Module, User (lecturer) and Grade.
/// </summary>
public sealed record StudentSummaryResponse(
    int StudentId, string FirstName, string LastName, string Email,
    int ModuleCount, int GradeCount, double? Average, double? CreditWeightedAverage,
    IReadOnlyList<ModuleGradeSummary> Modules, IReadOnlyList<ApiLink> Links);

/// <summary>A student's results in one module.</summary>
public sealed record ModuleGradeSummary(
    int ModuleId, string Code, string Name, int Credits, string? LecturerEmail,
    int GradeCount, double? Average, GradebookGrade? LastGrade, IReadOnlyList<ApiLink> Links);
