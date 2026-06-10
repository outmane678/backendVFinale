using backendVFinale.DTOs.Diagnostic;
using backendVFinale.DTOs.Merged;
using backendVFinale.Models.Pointage;
using backendVFinale.Models.Production;
using backendVFinale.Repositories.Interfaces;
using backendVFinale.Services.Interfaces;

namespace backendVFinale.Services.Implementations;

/// <summary>
/// Orchestre la fusion Production × Pointage par clé Matricule|Date.
/// Toute l'infrastructure SQL est déléguée aux repositories.
/// </summary>
public class MergeService(
    IProductionRepository prodRepo,
    IPointageRepository   ptRepo,
    ISnapshotService      snapshot,
    ILogger<MergeService> logger) : IMergeService
{
    // ─────────────────────────────────────────────────────────────────────
    //  Point d'entrée public — données paginées depuis le snapshot
    // ─────────────────────────────────────────────────────────────────────
    public async Task<MergedDataResponseDto> GetMergedDataAsync(MergedDataFilterDto filters)
    {
        var t0 = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();

        await snapshot.EnsureTablesAsync();

        var status = await snapshot.GetStatusAsync();
        bool needsBuild = status == null
                       || status.Status != "ready"
                       || status.RowCount == 0
                       || status.Status  == "error";

        if (needsBuild)
        {
            logger.LogInformation("Snapshot absent/vide/erreur — build initial...");
            await snapshot.BuildAsync();
            status = await snapshot.GetStatusAsync();
        }

        var statsTask = snapshot.GetStatsAsync(filters);
        var dataTask  = snapshot.ReadPaginatedAsync(filters);
        await Task.WhenAll(statsTask, dataTask);

        var stats             = statsTask.Result;
        var (data, totalRows) = dataTask.Result;

        int page       = Math.Max(1, filters.Page);
        int limit      = Math.Clamp(filters.Limit, 10, 500);
        int totalPages = limit > 0 ? (int)Math.Ceiling((double)totalRows / limit) : 0;
        long duration  = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds() - t0;

        return new MergedDataResponseDto
        {
            Data  = data,
            Stats = stats,
            Pagination = new MergedPaginationDto
            {
                Page       = page,
                Limit      = limit,
                TotalRows  = totalRows,
                TotalPages = totalPages
            },
            Meta = new MergedMetaDto
            {
                Source          = "snapshot",
                SnapshotBuiltAt = status?.LastBuildAt,
                SnapshotRows    = status?.RowCount ?? 0,
                DurationMs      = duration,
                Filters         = new { filters.StartDate, filters.EndDate, filters.Equipe, filters.Fonction, filters.Uap },
                GeneratedAt     = DateTime.UtcNow.ToString("o")
            }
        };
    }

    public async Task<MergedStatsDto> GetStatsAsync(MergedDataFilterDto filters)
    {
        await snapshot.EnsureTablesAsync();
        return await snapshot.GetStatsAsync(filters);
    }

    // ─────────────────────────────────────────────────────────────────────
    //  Fusion brute SANS filtres — utilisée par le build snapshot
    // ─────────────────────────────────────────────────────────────────────
    public async Task<List<MergedRow>> GetMergedDataRawAsync()
    {
        var t0 = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();

        const string start = "2025-01-02";
        const string end   = "2026-12-31";

        var prodTask = prodRepo.FetchAsync(start, end);

        Dictionary<string, PointageRow> pointageData;
        try
        {
            pointageData = await ptRepo.FetchAsync(start, end);
        }
        catch (Exception ex)
        {
            logger.LogWarning(ex, "Base Pointage indisponible — fusion sans données RH");
            pointageData = new Dictionary<string, PointageRow>(StringComparer.OrdinalIgnoreCase);
        }

        var prodData = await prodTask;
        var merged   = MergeDatasets(prodData, pointageData);

        logger.LogInformation("Fusion brute terminée en {Ms}ms — {N} enregistrements",
            DateTimeOffset.UtcNow.ToUnixTimeMilliseconds() - t0, merged.Count);
        return merged;
    }

    // ─────────────────────────────────────────────────────────────────────
    //  Valeurs distinctes pour les filtres UI
    // ─────────────────────────────────────────────────────────────────────
    public async Task<MergedFiltersDto> GetFilterValuesAsync()
    {
        MergedFiltersDto result;
        try
        {
            result = await prodRepo.GetFilterValuesAsync();
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Erreur lecture filtres Production DB");
            result = new MergedFiltersDto();
        }

        try
        {
            result.Departements = await ptRepo.GetDepartementsAsync();
        }
        catch (Exception ex)
        {
            logger.LogWarning(ex, "Base Pointage indisponible pour les départements");
        }

        return result;
    }

    // ─────────────────────────────────────────────────────────────────────
    //  Diagnostic — compare les formats Matricule des deux bases
    // ─────────────────────────────────────────────────────────────────────
    public async Task<DiagnosticResultDto> GetDiagnosticAsync()
    {
        var prodTask = prodRepo.GetDiagnosticSampleAsync();
        var ptTask   = ptRepo.GetDiagnosticSampleAsync();
        await Task.WhenAll(prodTask, ptTask);

        return new DiagnosticResultDto
        {
            Production = prodTask.Result,
            Pointage   = ptTask.Result
        };
    }

    // ─────────────────────────────────────────────────────────────────────
    //  Fusion O(n+m) en mémoire — algorithme LEFT JOIN par Matricule|Date
    // ─────────────────────────────────────────────────────────────────────
    private List<MergedRow> MergeDatasets(
        List<ProductionRow>                 prodData,
        Dictionary<string, PointageRow>     pointageMap)
    {
        if (prodData.Count > 0)
        {
            var sample = prodData.Take(5).Select(p => $"\"{p.Matricule}|{p.Date}\"");
            logger.LogInformation("Sample clés Production : [{Keys}]", string.Join(", ", sample));
        }
        if (pointageMap.Count > 0)
        {
            var sample = pointageMap.Keys.Take(5).Select(k => $"\"{k}\"");
            logger.LogInformation("Sample clés Pointage   : [{Keys}]", string.Join(", ", sample));
        }
        else
        {
            logger.LogWarning("Pointage MAP vide — aucune donnée RH disponible pour la fusion");
        }

        var merged  = new List<MergedRow>(prodData.Count);
        int matches = 0;

        foreach (var prod in prodData)
        {
            string key = $"{prod.Matricule}|{prod.Date}";
            pointageMap.TryGetValue(key, out var pt);
            if (pt != null) matches++;

            merged.Add(new MergedRow
            {
                Date                 = prod.Date,
                Matricule            = prod.Matricule,
                Fonction             = prod.Fonction,
                Production           = prod.Production,
                Equipe               = prod.Equipe,
                SecteurSource        = prod.SecteurSource,
                ActiviteCode         = prod.ActiviteCode,
                SourceId             = prod.SourceId,
                UAP                  = prod.UAP,
                Nom                  = pt?.Nom,
                Prenom               = pt?.Prenom,
                DEPT                 = pt?.DEPT,
                Activite             = pt?.Activite,
                PresenceReelle       = pt?.PresenceReelle,
                OvertimeHours        = pt?.OvertimeHours,
                RetardBrutMin        = pt?.RetardBrutMin,
                RetardMetierMin      = pt?.RetardMetierMin,
                IsAbsent             = pt?.IsAbsent,
                AbsNonJustifiee      = pt?.AbsNonJustifiee,
                DureeAbsNonJustifiee = pt?.DureeAbsNonJustifiee,
                Entree1              = pt?.Entree1,
                Sortie1              = pt?.Sortie1,
                Entree2              = pt?.Entree2,
                Sortie2              = pt?.Sortie2,
                // ── nouvelles colonnes production ──────────────────────
                Tfonct        = prod.Tfonct,
                Tppan         = prod.Tppan,
                NbPannes      = prod.NbPannes,
                NbOperateur   = prod.NbOperateur,
                Objectif      = prod.Objectif,
                ObjectifPdc   = prod.ObjectifPdc,
                Cadence       = prod.Cadence,
                Projet        = prod.Projet,
                Superviseur   = prod.Superviseur,
                Trs           = prod.Trs,
                QuantiteRebut = prod.QuantiteRebut,
                TauxRebut     = prod.TauxRebut,
                Chafab        = prod.Chafab,
            });
        }

        logger.LogInformation("Fusion: {Total} enregistrements — {M} matchs Pointage ({Pct}%)",
            merged.Count, matches,
            merged.Count > 0 ? Math.Round((double)matches / merged.Count * 100, 1) : 0);

        return merged;
    }
}
