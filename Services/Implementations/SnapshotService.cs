using backendVFinale.DTOs.Merged;
using backendVFinale.DTOs.Snapshot;
using backendVFinale.Models.Pointage;
using backendVFinale.Repositories.Interfaces;
using backendVFinale.Services.Interfaces;

namespace backendVFinale.Services.Implementations;

/// <summary>
/// Orchestre le cycle de vie du snapshot (build, statut, lecture).
/// Toute l'infrastructure SQL est déléguée à ISnapshotRepository.
/// </summary>
public class SnapshotService : ISnapshotService
{
    private readonly ISnapshotRepository      _repo;
    private readonly IServiceScopeFactory     _scopeFactory;
    private readonly ILogger<SnapshotService> _logger;
    private readonly SemaphoreSlim            _buildLock = new(1, 1);
    private readonly SemaphoreSlim            _initLock  = new(1, 1);
    private bool _tablesReady;

    public SnapshotService(
        ISnapshotRepository      repo,
        IServiceScopeFactory     scopeFactory,
        ILogger<SnapshotService> logger)
    {
        _repo         = repo;
        _scopeFactory = scopeFactory;
        _logger       = logger;
    }

    // ─────────────────────────────────────────────────────────────────────
    //  Création des tables (idempotente — vérifiée une seule fois)
    // ─────────────────────────────────────────────────────────────────────
    public async Task EnsureTablesAsync()
    {
        if (_tablesReady) return;

        await _initLock.WaitAsync();
        try
        {
            if (_tablesReady) return;
            await _repo.EnsureTablesAsync();
            _tablesReady = true;
            _logger.LogInformation("Tables snapshot prêtes.");
        }
        finally
        {
            _initLock.Release();
        }
    }

    // ─────────────────────────────────────────────────────────────────────
    //  Statut
    // ─────────────────────────────────────────────────────────────────────
    public Task<SnapshotStatusDto?> GetStatusAsync() => _repo.GetStatusAsync();

    // ─────────────────────────────────────────────────────────────────────
    //  Build avec verrou anti-concurrence
    // ─────────────────────────────────────────────────────────────────────
    public async Task<SnapshotRebuildResponseDto> BuildAsync()
    {
        await _buildLock.WaitAsync();
        try
        {
            return await DoBuildAsync();
        }
        finally
        {
            _buildLock.Release();
        }
    }

    private async Task<SnapshotRebuildResponseDto> DoBuildAsync()
    {
        var t0 = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
        _logger.LogInformation("Build snapshot démarré.");

        await _repo.SetStatusAsync("building");

        try
        {
            List<MergedRow> allData;
            using (var scope = _scopeFactory.CreateScope())
            {
                var mergeService = scope.ServiceProvider.GetRequiredService<IMergeService>();
                allData = await mergeService.GetMergedDataRawAsync();
            }

            _logger.LogInformation("{N} lignes récupérées pour le snapshot.", allData.Count);

            await _repo.TruncateAsync();
            await _repo.BulkInsertAsync(allData);

            long duration = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds() - t0;
            await _repo.SetReadyAsync(allData.Count, duration);

            _logger.LogInformation("Snapshot terminé en {Ms}ms — {N} lignes.", duration, allData.Count);

            return new SnapshotRebuildResponseDto
            {
                Status     = "ready",
                RowCount   = allData.Count,
                DurationMs = duration
            };
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Erreur build snapshot");
            try { await _repo.SetStatusAsync("error"); } catch { /* ignore */ }
            throw;
        }
    }

    // ─────────────────────────────────────────────────────────────────────
    //  Délégation lecture → Repository
    // ─────────────────────────────────────────────────────────────────────
    public Task<(List<MergedDataRowDto> Data, int TotalRows)> ReadPaginatedAsync(MergedDataFilterDto filters)
        => _repo.ReadPaginatedAsync(filters);

    public Task<MergedStatsDto> GetStatsAsync(MergedDataFilterDto filters)
        => _repo.GetStatsAsync(filters);

    public Task<List<MergedRow>> ReadAllAsync(MergedDataFilterDto filters)
        => _repo.ReadAllAsync(filters);
}
