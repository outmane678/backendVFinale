using backendVFinale.DTOs.Merged;
using backendVFinale.Services.Interfaces;
using Microsoft.AspNetCore.Mvc;

namespace backendVFinale.Controllers;

[ApiController]
[Route("api")]
public class MergedDataController(
    IMergeService                    merge,
    ILogger<MergedDataController>    logger) : ControllerBase
{
    /// <summary>
    /// Diagnostic : compare 10 matricules de chaque base pour détecter les mismatches de format.
    /// GET /api/diagnostic
    /// </summary>
    [HttpGet("diagnostic")]
    public async Task<IActionResult> Diagnostic()
    {
        try
        {
            var result = await merge.GetDiagnosticAsync();
            return Ok(result);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Erreur diagnostic");
            return StatusCode(500, new { error = ex.Message });
        }
    }

    /// <summary>
    /// Données fusionnées paginées avec filtres.
    /// GET /api/merged-data
    /// </summary>
    [HttpGet("merged-data")]
    public async Task<IActionResult> GetMergedData([FromQuery] MergedDataFilterDto filters)
    {
        if (!string.IsNullOrWhiteSpace(filters.StartDate) && !DateTime.TryParse(filters.StartDate, out _))
            return BadRequest(new { error = "startDate invalide (format attendu : YYYY-MM-DD)" });
        if (!string.IsNullOrWhiteSpace(filters.EndDate) && !DateTime.TryParse(filters.EndDate, out _))
            return BadRequest(new { error = "endDate invalide (format attendu : YYYY-MM-DD)" });

        filters.Page  = Math.Max(1, filters.Page);
        // Limit=0 means return all rows (client handles pagination)
        filters.Limit = filters.Limit == 0 ? 0 : Math.Clamp(filters.Limit, 10, 10000);

        try
        {
            var result = await merge.GetMergedDataAsync(filters);
            return Ok(result);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Erreur merged-data");
            return StatusCode(500, new { error = ex.Message, detail = ex.InnerException?.Message });
        }
    }

    /// <summary>
    /// Stats agrégées depuis le snapshot.
    /// GET /api/stats
    /// </summary>
    [HttpGet("stats")]
    public async Task<IActionResult> GetStats([FromQuery] MergedDataFilterDto filters)
    {
        try
        {
            var stats = await merge.GetStatsAsync(filters);
            return Ok(new { success = true, stats });
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Erreur stats");
            return StatusCode(500, new { error = ex.Message });
        }
    }

    /// <summary>
    /// Valeurs distinctes pour les filtres UI.
    /// GET /api/filters
    /// </summary>
    [HttpGet("filters")]
    public async Task<IActionResult> GetFilters()
    {
        try
        {
            var filters = await merge.GetFilterValuesAsync();
            return Ok(new { success = true, filters });
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Erreur filters");
            return StatusCode(500, new { error = ex.Message });
        }
    }
}
