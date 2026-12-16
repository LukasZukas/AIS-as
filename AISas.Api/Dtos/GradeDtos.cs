using System.ComponentModel.DataAnnotations;

namespace AISas.Api.Dtos;

/// <summary>Request body for creating or updating a grade.</summary>
public class GradeRequest
{
    /// <summary>
    /// Grade on the 1-10 scale. Missing or non-numeric is a 400 (automatic model validation);
    /// a number outside 1-10 is a 422 (checked in the controller).
    /// </summary>
    [Required]
    public int? Value { get; set; }

    /// <summary>When the grade was given. Optional: defaults to now on create, unchanged on update.</summary>
    public DateTime? Date { get; set; }

    [MaxLength(500)]
    public string? Comment { get; set; }
}

/// <summary>A grade as returned by the API.</summary>
public sealed record GradeResponse(
    int Id, int Value, DateTime Date, string? Comment, int ModuleId, int StudentId, int? CreatedByUserId,
    IReadOnlyList<ApiLink> Links);
