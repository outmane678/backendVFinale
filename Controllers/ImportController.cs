using System.Runtime.Versioning;
using backendVFinale.DTOs.Import;
using backendVFinale.Mappers;
using backendVFinale.Repositories.Interfaces;
using backendVFinale.Services;
using backendVFinale.Services.Interfaces;
using Microsoft.AspNetCore.Mvc;

namespace backendVFinale.Controllers;

[ApiController]
[Route("api/[controller]")]
[SupportedOSPlatform("windows")]
public class ImportController(
    AccessImportService importService,
    ImportSchedulerService scheduler,
    IImportLogService importLogService,
    ISourceRepository sourceRepository,
    IConfiguration config) : ControllerBase
{
    /// <summary>
    /// Lance un import. Priorité : SourceId → Sources actives en DB → Dossier config.
    /// </summary>
    [HttpPost]
    public async Task<IActionResult> StartImport([FromBody] ImportRequestDto? request)
    {
        try
        {
            // Option 1 : Import d'une source spécifique
            if (request?.SourceId is > 0)
            {
                var source = await sourceRepository.GetByIdAsync(request.SourceId.Value);
                if (source is null)
                    return NotFound(new { success = false, error = $"Source {request.SourceId} introuvable." });
                if (string.IsNullOrWhiteSpace(source.Path))
                    return BadRequest(new { success = false, error = $"La source '{source.Name}' n'a pas de path." });

                var (msg, sectors) = importService.StartImportFromFiles(
                    [(source.SourceId, source.Path, source.SecteurCode, source.ActiviteCode)],
                    request.Sector);
                return Accepted(new { success = true, message = msg, source = source.Name, sectors });
            }

            // Option 2 : Import depuis toutes les Sources actives ou fallback scheduler
            _ = scheduler.RunImportAsync("manual");
            return Accepted(new { success = true, message = "Import lance depuis les Sources" });
        }
        catch (InvalidOperationException ex) { return Conflict(new { success = false, error = ex.Message }); }
        catch (ArgumentException ex)         { return BadRequest(new { success = false, error = ex.Message }); }
    }

    [HttpGet("status")]
    public IActionResult GetStatus()
        => Ok(ImportMapper.ToStatusDto(importService.GetState()));

    [HttpGet("history")]
    public async Task<IActionResult> GetHistory([FromQuery] int limit = 20)
        => Ok(await importLogService.GetHistoryAsync(limit));

    [HttpGet("next")]
    public IActionResult GetNextRun()
    {
        var enabled   = config.GetValue<bool>("ImportScheduler:Enabled");
        var runAtHour = config.GetValue<int>("ImportScheduler:RunAtHour");

        if (!enabled)
            return Ok(new ImportNextRunDto { Enabled = false, Message = "Scheduler desactive" });

        var now     = DateTime.Now;
        var nextRun = new DateTime(now.Year, now.Month, now.Day, runAtHour, 0, 0);
        if (nextRun <= now) nextRun = nextRun.AddDays(1);

        return Ok(new ImportNextRunDto
        {
            Enabled = true,
            NextRun = nextRun,
            InHours = Math.Round((nextRun - now).TotalHours, 1),
            Folder  = config["ImportScheduler:AccessFolder"],
        });
    }
}
