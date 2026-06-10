using backendVFinale.Services.Interfaces;
using Microsoft.AspNetCore.Mvc;

namespace backendVFinale.Controllers;

[ApiController]
[Route("api/[controller]")]
public class PdcController(IPdcService service) : ControllerBase
{
    [HttpGet]
    public async Task<IActionResult> GetAll([FromQuery] string? secteur)
        => Ok(await service.GetAllAsync(secteur));

    [HttpGet("{id:int}")]
    public async Task<IActionResult> GetById(int id)
    {
        var pdc = await service.GetByIdAsync(id);
        return pdc is null ? NotFound() : Ok(pdc);
    }
}
