using backendVFinale.DTOs.Analytics;
using backendVFinale.Services.Interfaces;
using Microsoft.AspNetCore.Mvc;

namespace backendVFinale.Controllers;

[ApiController]
[Route("api/analytics")]
public class AnalyticsController : ControllerBase
{
    private readonly IAnalyticsService _analytics;

    public AnalyticsController(IAnalyticsService analytics) => _analytics = analytics;

    /// <summary>
    /// Calcule les KPI Production/Retard/Absence/Présence/Overtime + 6 analyses avancées + insights.
    /// Query: startDate, endDate, equipe, fonction, uap, secteur, departement.
    /// </summary>
    [HttpGet]
    public async Task<IActionResult> GetAnalytics([FromQuery] AnalyticsFilterDto filters)
    {
        try
        {
            var result = await _analytics.GetAnalyticsAsync(filters);
            return Ok(result);
        }
        catch (Exception ex)
        {
            return StatusCode(500, new { success = false, error = ex.Message, context = "analytics" });
        }
    }
}
