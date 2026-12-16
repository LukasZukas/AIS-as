using System.ComponentModel.DataAnnotations;

namespace AISas.Api.Dtos;

/// <summary>Request body for creating or updating a module.</summary>
public class ModuleRequest
{
    [Required, MaxLength(200)]
    public string Name { get; set; } = "";

    [Required, MaxLength(20)]
    public string Code { get; set; } = "";

    [MaxLength(1000)]
    public string? Description { get; set; }

    [Range(1, 60)]
    public int Credits { get; set; }

    /// <summary>
    /// User id of the lecturer who teaches the module (must have the Lecturer role).
    /// Only an admin may set it; when a lecturer creates a module they become its lecturer.
    /// </summary>
    public int? LecturerId { get; set; }
}

/// <summary>A module as returned by the API.</summary>
public sealed record ModuleResponse(
    int Id, string Name, string Code, string? Description, int Credits, int? LecturerId, string? LecturerEmail,
    IReadOnlyList<ApiLink> Links);

/// <summary>
/// A module's gradebook: the module, its lecturer, every enrolled student and their grades,
/// with averages. Built from Module, User, Enrollment, Student and Grade.
/// </summary>
public sealed record GradebookResponse(
    int ModuleId, string ModuleName, string ModuleCode, int Credits, string? LecturerEmail,
    int StudentCount, int GradeCount, double? Average,
    IReadOnlyList<GradebookStudent> Students, IReadOnlyList<ApiLink> Links);

/// <summary>One student's row in a gradebook.</summary>
public sealed record GradebookStudent(
    int StudentId, string FirstName, string LastName, string Email, double? Average,
    IReadOnlyList<GradebookGrade> Grades, IReadOnlyList<ApiLink> Links);

/// <summary>A grade inside a gradebook or summary.</summary>
public sealed record GradebookGrade(int Id, int Value, DateTime Date, string? Comment);
