using backendVFinale.Services.Interfaces;
using Microsoft.AspNetCore.Mvc;

namespace backendVFinale.Controllers;

[ApiController]
[Route("api/snapshot")]
public class SnapshotController : ControllerBase
{
    private readonly ISnapshotService _snapshot;

    public SnapshotController(ISnapshotService snapshot) => _snapshot = snapshot;

    /// <summary>
    /// Reconstruit le snapshot MergedDataSnapshot depuis zéro.
    /// Déclenche une fusion Production+Pointage complète.
    /// </summary>
    [HttpPost("rebuild")]
    public async Task<IActionResult> Rebuild()
    {
        var result = await _snapshot.BuildAsync();
        return Ok(result);
    }

    /// <summary>Retourne le statut actuel du snapshot (lignes, date de build, durée).</summary>
    [HttpGet("status")]
    public async Task<IActionResult> Status()
    {
        await _snapshot.EnsureTablesAsync();
        var status = await _snapshot.GetStatusAsync();
        return Ok(new { success = true, snapshot = status });
    }
}
