using backendVFinale.DTOs.Merged;
using backendVFinale.DTOs.Snapshot;
using backendVFinale.Models.Pointage;

namespace backendVFinale.Services.Interfaces;

public interface ISnapshotService
{
    Task EnsureTablesAsync();
    Task<SnapshotStatusDto?> GetStatusAsync();
    Task<SnapshotRebuildResponseDto> BuildAsync();
    Task<(List<MergedDataRowDto> Data, int TotalRows)> ReadPaginatedAsync(MergedDataFilterDto filters);
    Task<MergedStatsDto> GetStatsAsync(MergedDataFilterDto filters);
    Task<List<MergedRow>> ReadAllAsync(MergedDataFilterDto filters);
}
