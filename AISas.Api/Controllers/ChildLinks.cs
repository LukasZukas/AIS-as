using AisAs.Api.Data;
using AISas.Api.Dtos;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace AISas.Api.Controllers;

/// <summary>Builds the list of a parent's children with links to their data.</summary>
internal static class ChildLinks
{
    public static async Task<IReadOnlyList<ChildResponse>> ForParent(AppDbContext db, IUrlHelper url, int parentUserId)
    {
        var children = await db.StudentParents
            .AsNoTracking()
            .Where(sp => sp.ParentUserId == parentUserId)
            .OrderBy(sp => sp.Student.FirstName)
            .Select(sp => new { sp.Student.Id, sp.Student.FirstName, sp.Student.LastName, sp.Student.Email })
            .ToListAsync();

        return children.Select(c => new ChildResponse(c.Id, c.FirstName, c.LastName, c.Email,
        [
            HypermediaLinks.Action(url, "summary", nameof(StudentSummaryController.Get), "StudentSummary", new { studentId = c.Id }),
            new ApiLink("modules", (url.Action(nameof(ModulesController.GetAll), "Modules") ?? "/api/modules") + $"?studentId={c.Id}", "GET")
        ])).ToList();
    }
}
