using backendVFinale.Services.Interfaces;
using Microsoft.AspNetCore.Mvc;

namespace backendVFinale.Controllers;

[ApiController]
[Route("api/[controller]")]
public class SecteursController(ISecteurService service) : ControllerBase
{
    [HttpGet]
    public async Task<IActionResult> GetAll()
        => Ok(await service.GetAllAsync());

    [HttpGet("{code}")]
    public async Task<IActionResult> GetByCode(string code)
    {
        var secteur = await service.GetByCodeAsync(code);
        return secteur is null ? NotFound() : Ok(secteur);
    }
}
