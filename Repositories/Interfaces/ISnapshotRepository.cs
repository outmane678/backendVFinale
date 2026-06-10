using System.Data;
using backendVFinale.DTOs.Merged;
using backendVFinale.DTOs.Snapshot;
using backendVFinale.Models.Pointage;

namespace backendVFinale.Repositories.Interfaces;

public interface ISnapshotRepository
{
    /// <summary>Crée les tables MergedDataSnapshot et SnapshotMeta si elles n'existent pas.</summary>
    Task EnsureTablesAsync();

    /// <summary>Lit le statut actuel du snapshot.</summary>
    Task<SnapshotStatusDto?> GetStatusAsync();

    /// <summary>Met à jour le statut dans SnapshotMeta.</summary>
    Task SetStatusAsync(string status);

    /// <summary>Vide la table MergedDataSnapshot (TRUNCATE).</summary>
    Task TruncateAsync();

    /// <summary>Insère en masse les données fusionnées via SqlBulkCopy.</summary>
    Task BulkInsertAsync(List<MergedRow> rows);

    /// <summary>Met à jour les métadonnées après un build réussi.</summary>
    Task SetReadyAsync(int rowCount, long durationMs);

    /// <summary>Lecture paginée depuis MergedDataSnapshot avec filtres.</summary>
    Task<(List<MergedDataRowDto> Data, int TotalRows)> ReadPaginatedAsync(MergedDataFilterDto filters);

    /// <summary>Calcul des stats agrégées depuis MergedDataSnapshot.</summary>
    Task<MergedStatsDto> GetStatsAsync(MergedDataFilterDto filters);

    /// <summary>Lecture complète (pour analytics).</summary>
    Task<List<MergedRow>> ReadAllAsync(MergedDataFilterDto filters);
}
