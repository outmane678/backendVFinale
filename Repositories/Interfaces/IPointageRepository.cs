using backendVFinale.DTOs.Diagnostic;
using backendVFinale.Models.Pointage;

namespace backendVFinale.Repositories.Interfaces;

public interface IPointageRepository
{
    /// <summary>Récupère toutes les entrées de pointage pour la période, indexées par "Matricule|Date".</summary>
    Task<Dictionary<string, PointageRow>> FetchAsync(string startDate, string endDate);

    /// <summary>Retourne les départements distincts disponibles dans TGPPER.</summary>
    Task<List<string>> GetDepartementsAsync();

    /// <summary>Retourne 10 lignes de diagnostic pour détecter les problèmes de format Matricule.</summary>
    Task<List<DiagnosticSampleDto>> GetDiagnosticSampleAsync();
}
