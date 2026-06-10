using backendVFinale.DTOs.Credential;
using backendVFinale.Services.Interfaces;
using Microsoft.AspNetCore.Mvc;

namespace backendVFinale.Controllers;

[ApiController]
[Route("api/[controller]")]
public class CredentialsController(ICredentialService service) : ControllerBase
{
    [HttpGet]
    public async Task<IActionResult> GetAll()
        => Ok(await service.GetAllAsync());

    [HttpGet("source/{sourceId:int}")]
    public async Task<IActionResult> GetBySource(int sourceId)
        => Ok(await service.GetBySourceIdAsync(sourceId));

    [HttpGet("{id:int}")]
    public async Task<IActionResult> GetById(int id)
    {
        var credential = await service.GetByIdAsync(id);
        return credential is null ? NotFound() : Ok(credential);
    }

    [HttpPost]
    public async Task<IActionResult> Create([FromBody] CreateCredentialDto dto)
    {
        try
        {
            var created = await service.CreateAsync(dto);
            return CreatedAtAction(nameof(GetById), new { id = created.Id }, created);
        }
        catch (ArgumentException ex)
        {
            return BadRequest(new { error = ex.Message });
        }
    }

    [HttpPut("{id:int}")]
    public async Task<IActionResult> Update(int id, [FromBody] UpdateCredentialDto dto)
    {
        try
        {
            var updated = await service.UpdateAsync(id, dto);
            return updated is null ? NotFound() : Ok(updated);
        }
        catch (ArgumentException ex)
        {
            return BadRequest(new { error = ex.Message });
        }
    }

    [HttpDelete("{id:int}")]
    public async Task<IActionResult> Delete(int id)
    {
        var deleted = await service.DeleteAsync(id);
        return deleted ? NoContent() : NotFound();
    }
}
