using backendVFinale.DTOs;
using backendVFinale.Services.Interfaces;
using Microsoft.AspNetCore.Mvc;

namespace backendVFinale.Controllers;

[ApiController]
[Route("api/[controller]")]
public class HrLinkController(IHrLinkService hrLinkService) : ControllerBase
{
    /// <summary>Get minimal profiles of all employees (for dropdowns / user pickers).</summary>
    [HttpGet("profiles/minimal")]
    public async Task<IActionResult> GetProfilesMinimal()
    {
        var profiles = await hrLinkService.GetProfilesMinimalAsync();
        return Ok(profiles ?? new List<ShortProfileResponseDto>());
    }

    /// <summary>Get full profile details for a specific employee by User ID.</summary>
    [HttpGet("profiles/{userId:int}")]
    public async Task<IActionResult> GetProfileByUserId(int userId)
    {
        var profile = await hrLinkService.GetProfileByUserIdAsync(userId);
        if (profile is null)
            return NotFound(new { error = $"Profile for User ID {userId} not found or HrLink API unreachable" });

        return Ok(profile);
    }

    /// <summary>Get all sites from HrLink.</summary>
    [HttpGet("sites")]
    public async Task<IActionResult> GetSites()
    {
        var sites = await hrLinkService.GetSitesAsync();
        return Ok(sites ?? new List<SiteDto>());
    }
}
