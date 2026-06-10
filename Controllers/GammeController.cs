using backendVFinale.Services.Interfaces;
using Microsoft.AspNetCore.Mvc;

namespace backendVFinale.Controllers;

[ApiController]
[Route("api/[controller]")]
public class GammeController(IGammeService service) : ControllerBase
{
    [HttpGet]
    public async Task<IActionResult> GetAll([FromQuery] string? secteur)
        => Ok(await service.GetAllAsync(secteur));

    [HttpGet("{id:int}")]
    public async Task<IActionResult> GetById(int id)
    {
        var gamme = await service.GetByIdAsync(id);
        return gamme is null ? NotFound() : Ok(gamme);
    }
}
