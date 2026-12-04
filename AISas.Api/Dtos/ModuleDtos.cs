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
}

/// <summary>A module as returned by the API.</summary>
public sealed record ModuleResponse(
    int Id, string Name, string Code, string? Description, int Credits,
    IReadOnlyList<ApiLink> Links);
