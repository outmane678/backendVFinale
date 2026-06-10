using backendVFinale.DTOs.SavedAnalysis;
using backendVFinale.Services.Interfaces;
using Microsoft.AspNetCore.Mvc;

namespace backendVFinale.Controllers;

[ApiController]
[Route("api/analyses")]
public class AnalysesController : ControllerBase
{
    private readonly ISavedAnalysisService _service;

    public AnalysesController(ISavedAnalysisService service) => _service = service;

    /// <summary>Liste toutes les analyses sauvegardées.</summary>
    [HttpGet]
    public async Task<IActionResult> List()
    {
        var analyses = await _service.GetAllAsync();
        return Ok(new { success = true, analyses });
    }

    /// <summary>Retourne une analyse par son identifiant.</summary>
    [HttpGet("{id}")]
    public async Task<IActionResult> GetById(string id)
    {
        var analysis = await _service.GetByIdAsync(id);
        return analysis == null
            ? NotFound(new { error = "Analyse introuvable" })
            : Ok(new { success = true, analysis });
    }

    /// <summary>Sauvegarde une nouvelle analyse.</summary>
    [HttpPost]
    public async Task<IActionResult> Create([FromBody] SaveAnalysisRequestDto request)
    {
        if (string.IsNullOrWhiteSpace(request.Titre) ||
            string.IsNullOrWhiteSpace(request.StartDate) ||
            string.IsNullOrWhiteSpace(request.EndDate))
        {
            return BadRequest(new { error = "Champs requis : titre, startDate, endDate" });
        }

        var analysis = await _service.CreateAsync(request);
        return StatusCode(201, new { success = true, analysis });
    }

    /// <summary>Renomme ou modifie la description d'une analyse existante.</summary>
    [HttpPut("{id}")]
    public async Task<IActionResult> Update(string id, [FromBody] UpdateAnalysisRequestDto request)
    {
        var analysis = await _service.UpdateAsync(id, request);
        return analysis == null
            ? NotFound(new { error = "Analyse introuvable" })
            : Ok(new { success = true, analysis });
    }

    /// <summary>Supprime une analyse.</summary>
    [HttpDelete("{id}")]
    public async Task<IActionResult> Delete(string id)
    {
        bool deleted = await _service.DeleteAsync(id);
        return deleted
            ? Ok(new { success = true, message = "Analyse supprimée" })
            : NotFound(new { error = "Analyse introuvable" });
    }
}
