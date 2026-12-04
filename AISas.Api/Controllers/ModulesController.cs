using AisAs.Api.Data;
using AISas.Api.Dtos;
using AISas.Api.tables;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace AISas.Api.Controllers;

/// <summary>Create, read, update and delete modules.</summary>
[ApiController]
[Route("api/modules")]
public class ModulesController : ControllerBase
{
    private readonly AppDbContext _db;

    public ModulesController(AppDbContext db) => _db = db;

    private ModuleResponse ToResponse(Module m)
    {
        var values = new { moduleId = m.Id };
        return new(m.Id, m.Name, m.Code, m.Description, m.Credits,
        [
            HypermediaLinks.Action(Url, "self", nameof(Get), "Modules", values),
            HypermediaLinks.Action(Url, "students", nameof(StudentsController.GetAll), "Students", values),
            HypermediaLinks.Action(Url, "update", nameof(Update), "Modules", values, "PUT"),
            HypermediaLinks.Action(Url, "delete", nameof(Delete), "Modules", values, "DELETE")
        ]);
    }

    private ObjectResult ModuleNotFound(int moduleId) =>
        Problem(title: "Module not found",
                detail: $"Module {moduleId} does not exist.",
                statusCode: StatusCodes.Status404NotFound);

    private ObjectResult DuplicateCode() =>
        Problem(title: "Duplicate module code",
                detail: "A module with this code already exists.",
                statusCode: StatusCodes.Status409Conflict);

    /// <summary>List modules, optionally filtered by name, code, and credits.</summary>
    [HttpGet]
    [ProducesResponseType(typeof(PagedResponse<ModuleResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<PagedResponse<ModuleResponse>>> GetAll(
        [FromQuery] PaginationQuery pagination, [FromQuery] ModuleFilter filter,
        CancellationToken cancellationToken)
    {
        if (!pagination.TryGetOffset(out var offset))
            return BadRequest(new ProblemDetails
            {
                Title = "Invalid pagination parameters",
                Detail = "The requested page offset is too large.",
                Status = StatusCodes.Status400BadRequest
            });

        var query = _db.Modules.AsNoTracking();
        if (!string.IsNullOrWhiteSpace(filter.Name))
            query = query.Where(m => m.Name.Contains(filter.Name));
        if (!string.IsNullOrWhiteSpace(filter.Code))
            query = query.Where(m => m.Code.Contains(filter.Code));
        if (filter.Credits.HasValue)
            query = query.Where(m => m.Credits == filter.Credits.Value);

        var totalCount = await query.CountAsync(cancellationToken);
        var modules = await query
            .OrderBy(m => m.Id)
            .Skip(offset)
            .Take(pagination.PageSize)
            .ToListAsync(cancellationToken);

        var totalPages = pagination.GetTotalPages(totalCount);
        return Ok(new PagedResponse<ModuleResponse>(
            modules.Select(ToResponse).ToArray(),
            pagination.Page,
            pagination.PageSize,
            totalCount,
            totalPages,
            HypermediaLinks.Page(Url, Request, "Modules", null, pagination, totalPages)));
    }

    /// <summary>Get one module.</summary>
    [HttpGet("{moduleId:int}")]
    [ProducesResponseType(typeof(ModuleResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<ModuleResponse>> Get(int moduleId)
    {
        var module = await _db.Modules.AsNoTracking().FirstOrDefaultAsync(m => m.Id == moduleId);
        if (module is null) return ModuleNotFound(moduleId);

        return Ok(ToResponse(module));
    }

    /// <summary>Create a module.</summary>
    [HttpPost]
    [ProducesResponseType(typeof(ModuleResponse), StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<ModuleResponse>> Create(ModuleRequest request)
    {
        if (await _db.Modules.AnyAsync(m => m.Code == request.Code))
            return DuplicateCode();

        var module = new Module
        {
            Name = request.Name,
            Code = request.Code,
            Description = request.Description,
            Credits = request.Credits
        };
        _db.Modules.Add(module);
        await _db.SaveChangesAsync();

        return CreatedAtAction(nameof(Get), new { moduleId = module.Id }, ToResponse(module));
    }

    /// <summary>Update a module.</summary>
    [HttpPut("{moduleId:int}")]
    [ProducesResponseType(typeof(ModuleResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<ModuleResponse>> Update(int moduleId, ModuleRequest request)
    {
        var module = await _db.Modules.FindAsync(moduleId);
        if (module is null) return ModuleNotFound(moduleId);

        if (await _db.Modules.AnyAsync(m => m.Code == request.Code && m.Id != moduleId))
            return DuplicateCode();

        module.Name = request.Name;
        module.Code = request.Code;
        module.Description = request.Description;
        module.Credits = request.Credits;
        await _db.SaveChangesAsync();

        return Ok(ToResponse(module));
    }

    /// <summary>Delete a module together with its enrollments and grades.</summary>
    [HttpDelete("{moduleId:int}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Delete(int moduleId)
    {
        var module = await _db.Modules.FindAsync(moduleId);
        if (module is null) return ModuleNotFound(moduleId);

        _db.Modules.Remove(module);
        await _db.SaveChangesAsync();

        return NoContent();
    }
}
