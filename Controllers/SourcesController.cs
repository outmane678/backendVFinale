using backendVFinale.DTOs.Source;
using backendVFinale.Services.Interfaces;
using Microsoft.AspNetCore.Mvc;

namespace backendVFinale.Controllers;

[ApiController]
[Route("api/[controller]")]
public class SourcesController(ISourceService service) : ControllerBase
{
    [HttpGet]
    public async Task<IActionResult> GetAll([FromQuery] bool includeArchived = false)
        => Ok(await service.GetAllAsync(includeArchived));

    [HttpGet("{id:int}")]
    public async Task<IActionResult> GetById(int id)
    {
        var source = await service.GetByIdAsync(id);
        return source is null ? NotFound() : Ok(source);
    }

    [HttpPost]
    public async Task<IActionResult> Create([FromBody] CreateSourceDto dto)
    {
        var created = await service.CreateAsync(dto);
        return CreatedAtAction(nameof(GetById), new { id = created.SourceId }, created);
    }

    [HttpPut("{id:int}")]
    public async Task<IActionResult> Update(int id, [FromBody] UpdateSourceDto dto)
    {
        var updated = await service.UpdateAsync(id, dto);
        return updated is null ? NotFound() : Ok(updated);
    }

    [HttpDelete("{id:int}")]
    public async Task<IActionResult> Delete(int id)
    {
        var deleted = await service.DeleteAsync(id);
        return deleted ? NoContent() : NotFound();
    }

    [HttpPatch("{id:int}/archive")]
    public async Task<IActionResult> Archive(int id)
    {
        var archived = await service.ArchiveAsync(id);
        return archived ? NoContent() : NotFound();
    }
}
