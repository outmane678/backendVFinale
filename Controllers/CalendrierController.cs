using backendVFinale.DTOs.Calendrier;
using backendVFinale.Services.Interfaces;
using Microsoft.AspNetCore.Mvc;

namespace backendVFinale.Controllers;

[ApiController]
[Route("api/[controller]")]
public class CalendrierController(ICalendrierService service) : ControllerBase
{
    [HttpGet]
    public async Task<IActionResult> GetAll([FromQuery] CalendrierFilterDto filter)
        => Ok(await service.GetFilteredAsync(filter));
}
