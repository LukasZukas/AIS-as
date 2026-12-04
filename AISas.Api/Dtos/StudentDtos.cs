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
