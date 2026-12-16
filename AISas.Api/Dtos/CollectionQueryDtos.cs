using System.ComponentModel.DataAnnotations;

namespace AISas.Api.Dtos;

public sealed class PaginationQuery
{
    [Range(1, int.MaxValue)]
    public int Page { get; set; } = 1;

    [Range(1, 100)]
    public int PageSize { get; set; } = 20;

    public bool TryGetOffset(out int offset)
    {
        var requestedOffset = ((long)Page - 1) * PageSize;
        if (requestedOffset > int.MaxValue)
        {
            offset = 0;
            return false;
        }

        offset = (int)requestedOffset;
        return true;
    }

    public int GetTotalPages(int totalCount) =>
        totalCount / PageSize + (totalCount % PageSize == 0 ? 0 : 1);
}

/// <summary>Optional filters for the module list.</summary>
public sealed record ModuleFilter
{
    [MaxLength(200)]
    public string? Name { get; init; }

    [MaxLength(20)]
    public string? Code { get; init; }

    [Range(1, 60)]
    public int? Credits { get; init; }

    /// <summary>Only modules this student is enrolled in (e.g. a parent's child).</summary>
    [Range(1, int.MaxValue)]
    public int? StudentId { get; init; }
}

/// <summary>Optional filters for a module's student list.</summary>
public sealed record StudentFilter
{
    [MaxLength(100)]
    public string? FirstName { get; init; }

    [MaxLength(100)]
    public string? LastName { get; init; }

    [MaxLength(200)]
    public string? Email { get; init; }
}

/// <summary>Optional filters for a student's grades in a module.</summary>
public sealed record GradeFilter
{
    [Range(1, 10)]
    public int? Value { get; init; }

    public DateOnly? DateFrom { get; init; }

    public DateOnly? DateTo { get; init; }
}