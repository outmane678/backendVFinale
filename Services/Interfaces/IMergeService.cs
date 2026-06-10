using backendVFinale.DTOs.Diagnostic;
using backendVFinale.DTOs.Merged;
using backendVFinale.Models.Pointage;

namespace backendVFinale.Services.Interfaces;

public interface IMergeService
{
    /// <summary>Retourne les données fusionnées paginées + stats depuis le snapshot.</summary>
    Task<MergedDataResponseDto> GetMergedDataAsync(MergedDataFilterDto filters);

    /// <summary>Retourne uniquement les stats globales depuis le snapshot.</summary>
    Task<MergedStatsDto> GetStatsAsync(MergedDataFilterDto filters);

    /// <summary>Retourne les valeurs distinctes pour les filtres UI.</summary>
    Task<MergedFiltersDto> GetFilterValuesAsync();

    /// <summary>Fusion brute complète (utilisée uniquement par le build snapshot).</summary>
    Task<List<MergedRow>> GetMergedDataRawAsync();

    /// <summary>Retourne 10 matricules de chaque base pour détecter les mismatches de format.</summary>
    Task<DiagnosticResultDto> GetDiagnosticAsync();
}
