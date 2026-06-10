using backendVFinale.DTOs.Diagnostic;
using backendVFinale.DTOs.Merged;
using backendVFinale.Models.Production;

namespace backendVFinale.Repositories.Interfaces;

public interface IProductionRepository
{
    /// <summary>Récupère toutes les lignes de fabrication OPERATEUR/REGLEUR pour la période.</summary>
    Task<List<ProductionRow>> FetchAsync(string startDate, string endDate);

    /// <summary>Retourne les valeurs distinctes disponibles pour les filtres UI (équipes, UAP…).</summary>
    Task<MergedFiltersDto> GetFilterValuesAsync();

    /// <summary>Retourne 10 lignes de diagnostic pour détecter les problèmes de format Matricule.</summary>
    Task<List<DiagnosticSampleDto>> GetDiagnosticSampleAsync();
}
