using System.Diagnostics;
using System.Runtime.Versioning;
using backendVFinale.Data;
using backendVFinale.Models;
using backendVFinale.Services.Interfaces;

namespace backendVFinale.Services;

[SupportedOSPlatform("windows")]
public class ImportSchedulerService : BackgroundService
{
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly IConfiguration _config;
    private readonly ILogger<ImportSchedulerService> _logger;
    private readonly AccessImportService _importService;

    public ImportSchedulerService(
        IServiceScopeFactory scopeFactory,
        IConfiguration config,
        ILogger<ImportSchedulerService> logger,
        AccessImportService importService)
    {
        _scopeFactory = scopeFactory;
        _config = config;
        _logger = logger;
        _importService = importService;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        var enabled = _config.GetValue<bool>("ImportScheduler:Enabled");
        if (!enabled)
        {
            _logger.LogInformation("Import scheduler est desactive (ImportScheduler:Enabled = false)");
            return;
        }

        _logger.LogInformation("Import scheduler demarre");

        while (!stoppingToken.IsCancellationRequested)
        {
            var delay = CalculateNextRunDelay();
            _logger.LogInformation("Prochain import planifie dans {Hours:F1}h ({NextRun:yyyy-MM-dd HH:mm})",
                delay.TotalHours, DateTime.Now.Add(delay));

            try
            {
                await Task.Delay(delay, stoppingToken);
            }
            catch (TaskCanceledException)
            {
                break;
            }

            await RunImportAsync("scheduler", stoppingToken);
        }
    }

    private TimeSpan CalculateNextRunDelay()
    {
        var runAtHour = _config.GetValue<int>("ImportScheduler:RunAtHour");
        var now = DateTime.Now;
        var nextRun = new DateTime(now.Year, now.Month, now.Day, runAtHour, 0, 0);

        if (nextRun <= now)
            nextRun = nextRun.AddDays(1);

        return nextRun - now;
    }

    public async Task RunImportAsync(string trigger, CancellationToken ct = default)
    {
        var sw = Stopwatch.StartNew();
        var log = new ImportLog
        {
            StartedAt = DateTime.UtcNow,
            Trigger = trigger
        };

        try
        {
            // Charger les Sources actives depuis la DB
            var sourcePaths = await LoadSourcePathsAsync();

            if (sourcePaths.Count == 0)
            {
                _logger.LogWarning("=== Import {Trigger} annule : aucune source configuree en base ===", trigger);
                log.Status = "skipped";
                log.ErrorMessage = "Aucune source configuree. Ajoutez des sources dans Gestion > Sources.";
                await SaveLogAsync(log);
                return;
            }

            string message;
            List<string> sectors;

            _logger.LogInformation("=== Import {Trigger} depuis {Count} source(s) ===", trigger, sourcePaths.Count);
            (message, sectors) = _importService.StartImportFromFiles(sourcePaths, null);

            // Attendre la fin de l'import
            while (_importService.GetState().Running)
            {
                if (ct.IsCancellationRequested) break;
                await Task.Delay(2000, ct);
            }

            var state = _importService.GetState();
            sw.Stop();

            log.FinishedAt       = DateTime.UtcNow;
            log.DurationMs       = (int)sw.ElapsedMilliseconds;
            log.SectorsProcessed = state.SectorsDone;
            log.TotalRowsInserted = state.TotalRows;
            log.Status           = state.Status == "done" ? "success" : "partial";
            log.ErrorMessage     = state.LastError;
            log.Details          = $"Secteurs: {string.Join(", ", sectors)} | {state.TotalRows} lignes";

            _logger.LogInformation("Import termine: {Status}, {Rows} lignes, {Duration}ms",
                log.Status, log.TotalRowsInserted, log.DurationMs);

            // Rebuild le snapshot pour inclure les nouvelles données importées
            if (state.Status == "done")
            {
                try
                {
                    _logger.LogInformation("Reconstruction automatique du snapshot...");
                    using var scope = _scopeFactory.CreateScope();
                    var snapshot = scope.ServiceProvider.GetRequiredService<ISnapshotService>();
                    await snapshot.EnsureTablesAsync();
                    var rebuildResult = await snapshot.BuildAsync();
                    _logger.LogInformation("Snapshot reconstruit: {Rows} lignes en {Ms}ms",
                        rebuildResult.RowCount, rebuildResult.DurationMs);
                }
                catch (Exception rebuildEx)
                {
                    _logger.LogError(rebuildEx, "Erreur lors de la reconstruction du snapshot apres import");
                }
            }
        }
        catch (InvalidOperationException ex) when (ex.Message.Contains("en cours"))
        {
            sw.Stop();
            log.FinishedAt = DateTime.UtcNow;
            log.DurationMs = (int)sw.ElapsedMilliseconds;
            log.Status = "skipped";
            log.ErrorMessage = "Un import etait deja en cours";
            _logger.LogWarning("Import ignore: un import est deja en cours");
        }
        catch (Exception ex)
        {
            sw.Stop();
            log.FinishedAt = DateTime.UtcNow;
            log.DurationMs = (int)sw.ElapsedMilliseconds;
            log.Status = "error";
            log.ErrorMessage = ex.Message;
            _logger.LogError(ex, "Import echoue");
        }

        await SaveLogAsync(log);
    }

    private async Task<List<(int sourceId, string path, string? secteurCode, string? activiteCode)>> LoadSourcePathsAsync()
    {
        var paths = new List<(int sourceId, string path, string? secteurCode, string? activiteCode)>();
        try
        {
            using var scope = _scopeFactory.CreateScope();
            var db = scope.ServiceProvider.GetRequiredService<GmdDbContext>();
            var sources = await Microsoft.EntityFrameworkCore.EntityFrameworkQueryableExtensions
                .ToListAsync(db.Sources.Where(s => !s.Archived && s.Path != null));

            foreach (var source in sources)
            {
                if (!string.IsNullOrWhiteSpace(source.Path))
                {
                    paths.Add((source.SourceId, source.Path, source.SecteurCode, source.ActiviteCode));
                    _logger.LogInformation("  Source [{Id}] {Name} → {Path}", source.SourceId, source.Name, source.Path);
                }
            }
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Impossible de charger les Sources depuis la DB, fallback dossier");
        }
        return paths;
    }

    private async Task SaveLogAsync(ImportLog log)
    {
        try
        {
            // Ecrire le log dans la même base que les données importées
            var useTestDb = _config.GetValue<bool>("ImportScheduler:UseTestDb");
            var connStr = useTestDb
                ? _config.GetConnectionString("GmdTest")
                : _config.GetConnectionString("GmdProject");

            using var conn = new Microsoft.Data.SqlClient.SqlConnection(connStr);
            await conn.OpenAsync();

            using var cmd = conn.CreateCommand();
            cmd.CommandText = """
                INSERT INTO IMPORT_LOG (StartedAt, FinishedAt, DurationMs, Status, SectorsProcessed, TotalRowsInserted, Details, ErrorMessage, [Trigger])
                VALUES (@startedAt, @finishedAt, @durationMs, @status, @sectorsProcessed, @totalRows, @details, @errorMessage, @trigger)
            """;
            cmd.Parameters.AddWithValue("@startedAt",        log.StartedAt);
            cmd.Parameters.AddWithValue("@finishedAt",       (object?)log.FinishedAt ?? DBNull.Value);
            cmd.Parameters.AddWithValue("@durationMs",       log.DurationMs);
            cmd.Parameters.AddWithValue("@status",           log.Status ?? "unknown");
            cmd.Parameters.AddWithValue("@sectorsProcessed", log.SectorsProcessed);
            cmd.Parameters.AddWithValue("@totalRows",        log.TotalRowsInserted);
            cmd.Parameters.AddWithValue("@details",          (object?)log.Details ?? DBNull.Value);
            cmd.Parameters.AddWithValue("@errorMessage",     (object?)log.ErrorMessage ?? DBNull.Value);
            cmd.Parameters.AddWithValue("@trigger",          log.Trigger ?? "manual");
            await cmd.ExecuteNonQueryAsync();

            _logger.LogInformation("Log import sauvegarde dans {Db}", useTestDb ? "GMD_PROJECT_TEST" : "GMD_PROJECT");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Impossible de sauvegarder le log d'import");
        }
    }
}
