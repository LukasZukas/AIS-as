using System.Globalization;
using AISas.Api.Dtos;
using Microsoft.AspNetCore.Mvc;

namespace AISas.Api.Controllers;

internal static class HypermediaLinks
{
    public static ApiLink Action(
        IUrlHelper url, string rel, string action, string controller, object? values, string method = "GET") =>
        new(rel, url.Action(action, controller, values)
            ?? throw new InvalidOperationException($"Could not generate a URL for {controller}.{action}."), method);

    public static IReadOnlyList<ApiLink> Page(
        IUrlHelper url, HttpRequest request, string controller, object? values,
        PaginationQuery pagination, int totalPages)
    {
        var path = Action(url, "self", nameof(ModulesController.GetAll), controller, values).Href;

        ApiLink PageLink(string rel, int page)
        {
            var parameters = request.Query
                .Where(q => !q.Key.Equals("page", StringComparison.OrdinalIgnoreCase)
                    && !q.Key.Equals("pageSize", StringComparison.OrdinalIgnoreCase))
                .SelectMany(q => q.Value.Select(value => new KeyValuePair<string, string?>(q.Key, value)))
                .ToList();
            parameters.Add(new("page", page.ToString(CultureInfo.InvariantCulture)));
            parameters.Add(new("pageSize", pagination.PageSize.ToString(CultureInfo.InvariantCulture)));
            return new ApiLink(rel, path + QueryString.Create(parameters), "GET");
        }

        var links = new List<ApiLink> { PageLink("self", pagination.Page) };
        if (pagination.Page > 1 && totalPages > 0)
            links.Add(PageLink("previous", Math.Min(pagination.Page - 1, totalPages)));
        if (pagination.Page < totalPages)
            links.Add(PageLink("next", pagination.Page + 1));
        links.Add(Action(url, "create", nameof(ModulesController.Create), controller, values, "POST"));
        return links;
    }
}
