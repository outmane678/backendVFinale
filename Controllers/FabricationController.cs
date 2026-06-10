using backendVFinale.DTOs.Fabrication;
using backendVFinale.Services.Interfaces;
using Microsoft.AspNetCore.Mvc;

namespace backendVFinale.Controllers;

[ApiController]
[Route("api/[controller]")]
public class FabricationController(IFabricationService service) : ControllerBase
{
    [HttpGet]
    public async Task<IActionResult> GetAll([FromQuery] FabricationFilterDto filter)
        => Ok(await service.GetAllAsync(filter));

    [HttpGet("{id:int}")]
    public async Task<IActionResult> GetById(int id)
    {
        var fab = await service.GetByIdAsync(id);
        return fab is null ? NotFound() : Ok(fab);
    }

    [HttpGet("stats")]
    public async Task<IActionResult> GetStats(
        [FromQuery] string? secteur,
        [FromQuery] string? activite)
        => Ok(await service.GetStatsAsync(secteur, activite));
}
