namespace AISas.Api.Dtos;

/// <summary>A related resource or action available through the API.</summary>
public sealed record ApiLink(string Rel, string Href, string Method);

/// <summary>A page of results and links to related pages.</summary>
public sealed record PagedResponse<T>(
    IReadOnlyList<T> Items,
    int Page,
    int PageSize,
    int TotalCount,
    int TotalPages,
    IReadOnlyList<ApiLink> Links);