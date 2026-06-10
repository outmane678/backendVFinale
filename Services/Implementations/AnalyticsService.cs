using backendVFinale.DTOs.Analytics;
using backendVFinale.DTOs.Merged;
using backendVFinale.Models.Pointage;
using backendVFinale.Services.Interfaces;

namespace backendVFinale.Services.Implementations;

/// <summary>
/// Calcule les KPI Production/Retard/Absence/Présence/Overtime et 6 analyses avancées.
/// Port complet de analyticsService.js (Node.js) vers C#.
/// </summary>
public class AnalyticsService : IAnalyticsService
{
    private readonly ISnapshotService _snapshot;
    private readonly ILogger<AnalyticsService> _logger;

    public AnalyticsService(ISnapshotService snapshot, ILogger<AnalyticsService> logger)
    {
        _snapshot = snapshot;
        _logger   = logger;
    }

    public async Task<AnalyticsResponseDto> GetAnalyticsAsync(AnalyticsFilterDto f)
    {
        var t0 = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();

        await _snapshot.EnsureTablesAsync();

        var filters = new MergedDataFilterDto
        {
            StartDate  = f.StartDate,
            EndDate    = f.EndDate,
            Equipe     = f.Equipe,
            Fonction   = f.Fonction,
            Uap        = f.Uap,
            Secteur    = f.Secteur,
            Activite   = f.Activite,
            Limit      = 99999,
            Page       = 1
        };

        var data = await _snapshot.ReadAllAsync(filters);
        _logger.LogInformation("Analytics — {N} enregistrements chargés.", data.Count);

        if (data.Count == 0)
        {
            return new AnalyticsResponseDto
            {
                Kpis     = null,
                Analyses = null,
                Insights = [],
                Meta     = new AnalyticsMetaDto
                {
                    RecordCount = 0,
                    DurationMs  = 0,
                    StartDate   = f.StartDate ?? "",
                    EndDate     = f.EndDate   ?? ""
                }
            };
        }

        var kpis     = ComputeKPIs(data);
        var analyses = ComputeAnalyses(data);
        var insights = GenerateInsights(kpis, analyses);

        return new AnalyticsResponseDto
        {
            Kpis     = kpis,
            Analyses = analyses,
            Insights = insights,
            Meta     = new AnalyticsMetaDto
            {
                RecordCount = data.Count,
                DurationMs  = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds() - t0,
                StartDate   = f.StartDate ?? "",
                EndDate     = f.EndDate   ?? ""
            }
        };
    }

    // ═══════════════════════════════════════════════════════════════════
    //  UTILITAIRES STATISTIQUES
    // ═══════════════════════════════════════════════════════════════════

    private static double Sum(IEnumerable<MergedRow> rows, Func<MergedRow, double?> sel)
        => rows.Sum(r => sel(r) ?? 0);

    private static double Avg(IEnumerable<MergedRow> rows, Func<MergedRow, double?> sel)
    {
        var list = rows.ToList();
        return list.Count == 0 ? 0 : Sum(list, sel) / list.Count;
    }

    private static double MaxV(IEnumerable<MergedRow> rows, Func<MergedRow, double?> sel)
    {
        var list = rows.ToList();
        return list.Count == 0 ? 0 : list.Max(r => sel(r) ?? 0);
    }

    private static double Rnd(double v, int d = 1)
    {
        double factor = Math.Pow(10, d);
        return Math.Round(v * factor) / factor;
    }

    private static double StdDev(IEnumerable<MergedRow> rows, Func<MergedRow, double?> sel)
    {
        var vals = rows.Select(r => sel(r) ?? 0).ToList();
        if (vals.Count < 2) return 0;
        double m = vals.Average();
        return Math.Sqrt(vals.Sum(v => Math.Pow(v - m, 2)) / vals.Count);
    }

    private static double CV(IEnumerable<MergedRow> rows, Func<MergedRow, double?> sel)
    {
        var list = rows.ToList();
        double m = Avg(list, sel);
        return m > 0 ? StdDev(list, sel) / m : 0;
    }

    private static Dictionary<string, List<MergedRow>> GroupBy(IEnumerable<MergedRow> rows, Func<MergedRow, string?> key)
        => rows.GroupBy(r => key(r) ?? "N/A").ToDictionary(g => g.Key, g => g.ToList());

    private static List<GroupValueDto> GroupSum(IEnumerable<MergedRow> rows, Func<MergedRow, string?> key, Func<MergedRow, double?> val)
        => GroupBy(rows, key)
            .Select(g => new GroupValueDto { Label = g.Key, Value = Rnd(Sum(g.Value, val), 0), Count = g.Value.Count })
            .OrderByDescending(x => x.Value).ToList();

    private static List<GroupValueDto> GroupAvg(IEnumerable<MergedRow> rows, Func<MergedRow, string?> key, Func<MergedRow, double?> val)
        => GroupBy(rows, key)
            .Select(g => new GroupValueDto { Label = g.Key, Value = Rnd(Avg(g.Value, val), 1), Count = g.Value.Count })
            .OrderByDescending(x => x.Value).ToList();

    private static List<GroupValueDto> GroupRate(IEnumerable<MergedRow> rows, Func<MergedRow, string?> key, Func<MergedRow, bool> pred)
        => GroupBy(rows, key)
            .Select(g => new GroupValueDto
            {
                Label = g.Key,
                Value = Rnd(g.Value.Count == 0 ? 0 : (double)g.Value.Count(pred) / g.Value.Count * 100, 1),
                Count = g.Value.Count
            })
            .OrderByDescending(x => x.Value).ToList();

    private static bool IsAbs(MergedRow r)  => r.IsAbsent == true;
    private static bool HasRet(MergedRow r) => (r.RetardMetierMin ?? 0) > 0;

    // ═══════════════════════════════════════════════════════════════════
    //  KPI GLOBAUX
    // ═══════════════════════════════════════════════════════════════════

    private KpisDto ComputeKPIs(List<MergedRow> data)
    {
        var absent   = data.Where(IsAbs).ToList();
        var withRet  = data.Where(HasRet).ToList();
        var withPres = data.Where(r => (r.PresenceReelle ?? 0) > 0).ToList();
        var withOT   = data.Where(r => (r.OvertimeHours  ?? 0) > 0).ToList();
        var withProd = data.Where(r => (r.Production     ?? 0) > 0).ToList();

        var dates      = data.Select(r => (r.Date ?? "").Substring(0, Math.Min(10, (r.Date ?? "").Length))).Where(d => d.Length > 0).ToHashSet();
        var matricules = data.Select(r => r.Matricule).Where(m => m != null).ToHashSet();
        double totalProd = Sum(withProd, r => r.Production);

        return new KpisDto
        {
            Production = new ProductionKpiDto
            {
                Total          = Rnd(totalProd, 0),
                AvgPerDay      = Rnd(dates.Count > 0      ? totalProd / dates.Count      : 0, 0),
                AvgPerEmployee = Rnd(matricules.Count > 0 ? totalProd / matricules.Count : 0, 0),
                NbDays         = dates.Count,
                NbEmployees    = matricules.Count,
                ByEquipe       = GroupSum(withProd, r => r.Equipe,        r => r.Production),
                BySecteur      = GroupSum(withProd, r => r.SecteurSource, r => r.Production).Take(10).ToList()
            },
            Retard = new RetardKpiDto
            {
                Count        = withRet.Count,
                Avg          = Rnd(Avg(withRet, r => r.RetardMetierMin), 1),
                Max          = Rnd(MaxV(data, r => r.RetardMetierMin), 0),
                TauxEmployes = Rnd(matricules.Count > 0
                    ? (double)withRet.Select(r => r.Matricule).Distinct().Count() / matricules.Count * 100 : 0, 1),
                TauxJournees = Rnd(data.Count > 0 ? (double)withRet.Count / data.Count * 100 : 0, 1),
                ByEquipe     = GroupAvg(data, r => r.Equipe,        r => r.RetardMetierMin),
                BySecteur    = GroupAvg(data, r => r.SecteurSource, r => r.RetardMetierMin).Take(10).ToList()
            },
            Absence = new AbsenceKpiDto
            {
                Count      = absent.Count,
                Taux       = Rnd(data.Count > 0 ? (double)absent.Count / data.Count * 100 : 0, 1),
                NjCount    = data.Count(r => (r.AbsNonJustifiee ?? 0) > 0),
                DureeNjMoy = Rnd(Avg(data.Where(r => (r.DureeAbsNonJustifiee ?? 0) > 0), r => r.DureeAbsNonJustifiee), 2),
                ByEquipe   = GroupRate(data, r => r.Equipe,        IsAbs),
                BySecteur  = GroupRate(data, r => r.SecteurSource, IsAbs).Take(10).ToList()
            },
            Presence = new PresenceKpiDto
            {
                Avg      = Rnd(Avg(withPres, r => r.PresenceReelle), 2),
                Taux     = Rnd(data.Count > 0 ? (double)(data.Count - absent.Count) / data.Count * 100 : 0, 1),
                ByEquipe = GroupAvg(data, r => r.Equipe,        r => r.PresenceReelle),
                BySecteur = GroupAvg(data, r => r.SecteurSource, r => r.PresenceReelle).Take(10).ToList()
            },
            Overtime = new OvertimeKpiDto
            {
                Total     = Rnd(Sum(data, r => r.OvertimeHours), 1),
                Avg       = Rnd(Avg(withOT, r => r.OvertimeHours), 2),
                ByEquipe  = GroupSum(data, r => r.Equipe,        r => r.OvertimeHours),
                BySecteur = GroupSum(data, r => r.SecteurSource, r => r.OvertimeHours).Take(10).ToList()
            },
            Trs = ComputeTrsKpi(data),
            Rebut = ComputeRebutKpi(data),
            Performance = ComputePerformanceKpi(data),
            Pannes = ComputePannesKpi(data)
        };
    }

    private TrsKpiDto ComputeTrsKpi(List<MergedRow> data)
    {
        var withTrs = data.Where(r => r.Trs.HasValue && r.Trs > 0).ToList();
        return new TrsKpiDto
        {
            Avg       = Rnd(Avg(withTrs, r => r.Trs), 1),
            ByEquipe  = GroupAvg(withTrs, r => r.Equipe,        r => r.Trs),
            BySecteur = GroupAvg(withTrs, r => r.SecteurSource, r => r.Trs).Take(10).ToList()
        };
    }

    private RebutKpiDto ComputeRebutKpi(List<MergedRow> data)
    {
        var withRebut = data.Where(r => r.QuantiteRebut.HasValue).ToList();
        var withTaux  = data.Where(r => r.TauxRebut.HasValue && r.TauxRebut > 0).ToList();
        return new RebutKpiDto
        {
            TotalQte  = Rnd(Sum(withRebut, r => r.QuantiteRebut), 0),
            TauxMoy   = Rnd(Avg(withTaux, r => r.TauxRebut), 2),
            ByEquipe  = GroupSum(withRebut, r => r.Equipe,        r => r.QuantiteRebut),
            BySecteur = GroupSum(withRebut, r => r.SecteurSource, r => r.QuantiteRebut).Take(10).ToList()
        };
    }

    private PerformanceKpiDto ComputePerformanceKpi(List<MergedRow> data)
    {
        var withObj = data.Where(r => (r.Objectif ?? 0) > 0 && r.Production.HasValue).ToList();
        double tauxGlobal = withObj.Count > 0
            ? Rnd(withObj.Average(r => (r.Production ?? 0) / r.Objectif!.Value * 100), 1)
            : 0;

        var byEquipe = withObj
            .GroupBy(r => r.Equipe ?? "(Inconnu)")
            .Select(g => new GroupValueDto
            {
                Label = g.Key,
                Value = Rnd(g.Average(r => (r.Production ?? 0) / r.Objectif!.Value * 100), 1),
                Count = g.Count()
            })
            .OrderByDescending(x => x.Value)
            .ToList();

        var bySecteur = withObj
            .GroupBy(r => r.SecteurSource ?? "(Inconnu)")
            .Select(g => new GroupValueDto
            {
                Label = g.Key,
                Value = Rnd(g.Average(r => (r.Production ?? 0) / r.Objectif!.Value * 100), 1),
                Count = g.Count()
            })
            .OrderByDescending(x => x.Value)
            .Take(10)
            .ToList();

        return new PerformanceKpiDto
        {
            Taux      = tauxGlobal,
            ByEquipe  = byEquipe,
            BySecteur = bySecteur
        };
    }

    private PannesKpiDto ComputePannesKpi(List<MergedRow> data)
    {
        var withPannes = data.Where(r => r.NbPannes.HasValue && r.NbPannes > 0).ToList();
        var dates = data.Select(r => (r.Date ?? "")[..Math.Min(10, (r.Date ?? "").Length)])
                        .Where(d => d.Length > 0).ToHashSet();
        double total = Sum(withPannes, r => r.NbPannes);
        return new PannesKpiDto
        {
            TotalPannes = Rnd(total, 0),
            MoyParJour  = Rnd(dates.Count > 0 ? total / dates.Count : 0, 2),
            ByEquipe    = GroupSum(withPannes, r => r.Equipe,        r => r.NbPannes),
            BySecteur   = GroupSum(withPannes, r => r.SecteurSource, r => r.NbPannes).Take(10).ToList()
        };
    }

    // ═══════════════════════════════════════════════════════════════════
    //  ANALYSES AVANCÉES
    // ═══════════════════════════════════════════════════════════════════

    private AnalysesDto ComputeAnalyses(List<MergedRow> data) => new()
    {
        ImpactRetard = AnalyseImpactRetard(data),
        Equipes      = AnalyseEquipes(data),
        Secteurs     = AnalyseSecteurs(data),
        Temporel     = AnalyseTemporel(data),
        Employes     = AnalyseEmployes(data),
        Stabilite    = AnalyseStabilite(data)
    };

    // ── Analyse 1 : Impact Retard ─────────────────────────────────────────
    private ImpactRetardDto AnalyseImpactRetard(List<MergedRow> data)
    {
        var sansRetard = data.Where(r => !HasRet(r) && (r.Production ?? 0) > 0).ToList();
        var avecRetard = data.Where(r =>  HasRet(r) && (r.Production ?? 0) > 0).ToList();

        double prodSans = Avg(sansRetard, r => r.Production);
        double prodAvec = Avg(avecRetard, r => r.Production);
        double perte    = prodSans > 0 ? Rnd((prodSans - prodAvec) / prodSans * 100, 1) : 0;

        var scatter = data
            .Where(r => r.RetardMetierMin.HasValue && (r.Production ?? 0) > 0)
            .Take(600)
            .Select(r => new ScatterPointDto { X = r.RetardMetierMin ?? 0, Y = r.Production ?? 0 })
            .ToList();

        var sorted = data.Where(r => (r.Production ?? 0) > 0).OrderBy(r => r.Production ?? 0).ToList();
        var q25    = sorted.Take(Math.Max(1, (int)(sorted.Count * 0.25))).ToList();
        double seuilCritique = Rnd(Avg(q25, r => r.RetardMetierMin), 0);

        var tranches = new[]
        {
            ("0 min",     (Func<MergedRow, bool>)(r => (r.RetardMetierMin ?? 0) == 0)),
            ("1–15 min",  r => (r.RetardMetierMin ?? 0) >  0  && (r.RetardMetierMin ?? 0) <= 15),
            ("15–30 min", r => (r.RetardMetierMin ?? 0) > 15  && (r.RetardMetierMin ?? 0) <= 30),
            ("30–60 min", r => (r.RetardMetierMin ?? 0) > 30  && (r.RetardMetierMin ?? 0) <= 60),
            ("> 60 min",  r => (r.RetardMetierMin ?? 0) > 60),
        }.Select(t =>
        {
            var rows     = data.Where(r => (r.Production ?? 0) > 0).Where(t.Item2).ToList();
            double avgProd = Rnd(Avg(rows, r => r.Production), 0);
            double avgPres = Rnd(Avg(rows, r => r.PresenceReelle), 2);
            double avgOT   = Rnd(Avg(rows, r => r.OvertimeHours), 2);
            var effRows    = rows.Where(r => ((r.PresenceReelle ?? 0) + (r.OvertimeHours ?? 0)) > 0).ToList();
            double effVal  = effRows.Count > 0
                ? effRows.Average(r => (r.Production ?? 0) / ((r.PresenceReelle ?? 0) + (r.OvertimeHours ?? 0)))
                : 0;
            return new TrancheRetardDto { Label = t.Item1, Count = rows.Count, AvgProd = avgProd, AvgPres = avgPres, AvgOT = avgOT, Efficacite = Rnd(effVal, 1) };
        }).ToList();

        return new ImpactRetardDto
        {
            ProdSansRetard = Rnd(prodSans, 0),
            ProdAvecRetard = Rnd(prodAvec, 0),
            Perte          = perte,
            SeuilCritique  = seuilCritique,
            Scatter        = scatter,
            Tranches       = tranches
        };
    }

    // ── Analyse 2 : Comparaison Équipes ──────────────────────────────────
    private List<EquipeAnalyseDto> AnalyseEquipes(List<MergedRow> data)
        => GroupBy(data, r => r.Equipe).Select(kvp =>
        {
            var rows    = kvp.Value;
            var withRet = rows.Where(HasRet).ToList();
            double cvProd = CV(rows.Where(r => (r.Production ?? 0) > 0), r => r.Production);
            double stab   = Rnd(
                (1 - Math.Min((double)rows.Count(IsAbs) / rows.Count, 1)) * 30 +
                (1 - Math.Min((double)withRet.Count    / rows.Count, 1)) * 30 +
                Math.Min(Avg(rows.Where(r => !IsAbs(r) && (r.PresenceReelle ?? 0) > 0), r => r.PresenceReelle) / 8, 1) * 25 +
                (1 - Math.Min(cvProd, 1)) * 15, 1);
            return new EquipeAnalyseDto
            {
                Label       = kvp.Key,
                Count       = rows.Count,
                ProdTotal   = Rnd(Sum(rows, r => r.Production), 0),
                AvgProd     = Rnd(Avg(rows.Where(r => (r.Production ?? 0) > 0), r => r.Production), 0),
                AvgObjectif = Rnd(Avg(rows.Where(r => (r.Objectif ?? 0) > 0), r => r.Objectif), 0),
                AvgPerf     = rows.Where(r => (r.Objectif ?? 0) > 0 && r.Production.HasValue).ToList() is var _wo && _wo.Count > 0
                                ? Rnd(_wo.Average(r => (r.Production ?? 0) / r.Objectif!.Value * 100), 1) : 0,
                TauxAbsence = Rnd((double)rows.Count(IsAbs) / rows.Count * 100, 1),
                RetardMoy   = Rnd(Avg(rows, r => r.RetardMetierMin), 1),
                PresenceMoy = Rnd(Avg(rows, r => r.PresenceReelle), 2),
                OvertimeMoy = Rnd(Avg(rows, r => r.OvertimeHours), 2),
                TauxRetard  = Rnd((double)withRet.Count / rows.Count * 100, 1),
                Stabilite   = stab
            };
        }).OrderByDescending(e => e.AvgProd).ToList();

    // ── Analyse 3 : Comparaison Secteurs ─────────────────────────────────
    private List<SecteurAnalyseDto> AnalyseSecteurs(List<MergedRow> data)
        => GroupBy(data, r => r.SecteurSource).Select(kvp =>
        {
            var rows    = kvp.Value;
            var withRet = rows.Where(HasRet).ToList();
            var withOT  = rows.Where(r => (r.OvertimeHours ?? 0) > 0).ToList();
            double cvProd = CV(rows.Where(r => (r.Production ?? 0) > 0), r => r.Production);
            double stab   = Rnd(
                (1 - Math.Min((double)rows.Count(IsAbs) / rows.Count, 1)) * 30 +
                (1 - Math.Min((double)withRet.Count    / rows.Count, 1)) * 30 +
                Math.Min(Avg(rows.Where(r => !IsAbs(r) && (r.PresenceReelle ?? 0) > 0), r => r.PresenceReelle) / 8, 1) * 25 +
                (1 - Math.Min(cvProd, 1)) * 15, 1);
            return new SecteurAnalyseDto
            {
                Label        = kvp.Key,
                Count        = rows.Count,
                ProdTotal    = Rnd(Sum(rows, r => r.Production), 0),
                AvgProd      = Rnd(Avg(rows.Where(r => (r.Production ?? 0) > 0), r => r.Production), 0),
                TauxAbsence  = Rnd((double)rows.Count(IsAbs) / rows.Count * 100, 1),
                RetardMoy    = Rnd(Avg(rows, r => r.RetardMetierMin), 1),
                PresenceMoy  = Rnd(Avg(rows, r => r.PresenceReelle), 2),
                OvertimeTotal = Rnd(Sum(rows, r => r.OvertimeHours), 1),
                TauxRetard   = Rnd((double)withRet.Count / rows.Count * 100, 1),
                DependanceOT = Rnd((double)withOT.Count / rows.Count * 100, 1),
                Stabilite    = stab
            };
        }).OrderByDescending(s => s.AvgProd).ToList();

    // ── Analyse 4 : Évolution temporelle ─────────────────────────────────
    private TemporelDto AnalyseTemporel(List<MergedRow> data)
    {
        var byMonth = data
            .Where(r => !string.IsNullOrEmpty(r.Date) && r.Date.Length >= 7)
            .GroupBy(r => r.Date![..7])
            .OrderBy(g => g.Key)
            .Select(g =>
            {
                var rows    = g.ToList();
                var withRet = rows.Where(HasRet).ToList();
                return new MonthlyDto
                {
                    Label       = g.Key,
                    Production  = Rnd(Sum(rows, r => r.Production), 0),
                    RetardMoy   = Rnd(Avg(withRet, r => r.RetardMetierMin), 1),
                    TauxAbsence = Rnd(rows.Count > 0 ? (double)rows.Count(IsAbs) / rows.Count * 100 : 0, 1),
                    Overtime    = Rnd(Sum(rows, r => r.OvertimeHours), 1),
                    PresenceMoy = Rnd(Avg(rows.Where(r => (r.PresenceReelle ?? 0) > 0), r => r.PresenceReelle), 2),
                    NbEmployes  = rows.Select(r => r.Matricule).Distinct().Count()
                };
            }).ToList();
        return new TemporelDto { Monthly = byMonth };
    }

    // ── Analyse 5 : Score Performance Employés ────────────────────────────
    private List<EmployeAnalyseDto> AnalyseEmployes(List<MergedRow> data)
    {
        var byMat = GroupBy(data, r => r.Matricule);

        // Étape 1 : stats brutes par employé
        var rawStats = byMat.Select(kvp =>
        {
            var rows   = kvp.Value;
            var present  = rows.Where(r => !IsAbs(r)).ToList();
            var withProd = rows.Where(r => (r.Production ?? 0) > 0).ToList();
            var withRet  = rows.Where(HasRet).ToList();
            var withOT   = rows.Where(r => (r.OvertimeHours ?? 0) > 0).ToList();

            double avgProd = Rnd(Avg(withProd, r => r.Production), 1);
            double avgPres = Rnd(Avg(present.Where(r => (r.PresenceReelle ?? 0) > 0), r => r.PresenceReelle), 2);
            double avgRet  = Rnd(Avg(withRet, r => r.RetardMetierMin), 1);
            double freqRet = Rnd(rows.Count > 0 ? (double)withRet.Count / rows.Count * 100 : 0, 1);
            double tauxAbs = Rnd(rows.Count > 0 ? (double)rows.Count(IsAbs) / rows.Count * 100 : 0, 1);
            double avgOT   = Rnd(Avg(withOT, r => r.OvertimeHours), 2);
            double freqOT  = Rnd(rows.Count > 0 ? (double)withOT.Count / rows.Count * 100 : 0, 1);

            // Coefficient de variation (régularité de production)
            double cvProd = 0;
            var prodVals = withProd.Select(r => r.Production ?? 0).ToList();
            if (prodVals.Count >= 3)
            {
                double m   = prodVals.Average();
                double variance = prodVals.Sum(v => Math.Pow(v - m, 2)) / prodVals.Count;
                cvProd = m > 0 ? Rnd(Math.Sqrt(variance) / m, 3) : 0;
            }

            return new
            {
                Matricule = kvp.Key ?? "",
                Fonction  = rows[0].Fonction  ?? "",
                Equipe    = rows[0].Equipe    ?? "",
                Secteur   = rows[0].SecteurSource ?? "",
                NbJours   = rows.Count,
                AvgProd = avgProd, AvgPres = avgPres, AvgRet = avgRet,
                FreqRet = freqRet, TauxAbs = tauxAbs, AvgOT = avgOT,
                FreqOT = freqOT, CvProd = cvProd
            };
        }).ToList();

        if (rawStats.Count == 0) return [];

        // Étape 2 : moyennes de référence par secteur
        var sectAvg = rawStats.GroupBy(s => s.Secteur.Length > 0 ? s.Secteur : "_global")
            .ToDictionary(g => g.Key, g => g.Average(s => s.AvgProd));

        // Percentile de production (rang normalisé 0–1)
        var sorted  = rawStats.OrderBy(s => s.AvgProd).ToList();
        int n       = sorted.Count;
        var rankMap = sorted.Select((s, i) => (s.Matricule, Rank: n > 1 ? (double)i / (n - 1) : 0.5))
                            .ToDictionary(x => x.Matricule, x => x.Rank);

        // Étape 3 : seuils métier
        const double presenceCible = 8.0;
        const double retardMax     = 60.0;
        const double freqRetMax    = 50.0;
        const double absMax        = 20.0;
        const double pctElite      = 0.85;
        const double pctTresPerf   = 0.65;
        const double pctProductif  = 0.40;

        return rawStats.Select(s =>
        {
            string sKey    = s.Secteur.Length > 0 ? s.Secteur : "_global";
            double sectRef = sectAvg.GetValueOrDefault(sKey, 1);
            double indProd = sectRef > 0 ? Rnd(s.AvgProd / sectRef, 3) : 0;
            double prodPct  = Rnd(indProd * 100, 1);
            double prodPerc = rankMap.GetValueOrDefault(s.Matricule, 0.5);

            double prodScore = Rnd(prodPerc * 40, 2);
            double stabScore = Rnd(Math.Max(0, 1 - Math.Min(s.CvProd, 1)) * 15, 2);
            double retDurPts  = Rnd(Math.Max(0, 1 - s.AvgRet  / retardMax)   * 12, 2);
            double retFreqPts = Rnd(Math.Max(0, 1 - s.FreqRet / freqRetMax)  *  8, 2);
            double retScore   = Rnd(retDurPts + retFreqPts, 2);
            double absScore   = Rnd(Math.Max(0, 1 - s.TauxAbs / absMax) * 15, 2);
            double presScore  = Rnd(Math.Min(s.AvgPres > 0 ? s.AvgPres / presenceCible : 0, 1) * 10, 2);
            double total      = Rnd(Math.Min(100, prodScore + stabScore + retScore + absScore + presScore), 1);

            bool hasCritFailure = s.TauxAbs > 30 || (s.FreqRet > 60 && s.AvgRet > 45);
            string categorie = hasCritFailure || total < 25 ? "critique"
                : prodPerc >= pctElite    && total >= 87 ? "elite"
                : prodPerc >= pctTresPerf && total >= 73 ? "tresperf"
                : prodPerc >= pctProductif && total >= 58 ? "productif"
                : total >= 43 ? "moyen"
                : total >= 28 ? "sousperf"
                : "critique";

            var successes = new List<string>();
            if (prodPerc >= 0.85) successes.Add("Haute productivité");
            else if (prodPerc >= 0.65) successes.Add("Bonne productivité");
            if (stabScore >= 13)   successes.Add("Production stable");
            if (retScore  >= 18)   successes.Add("Ponctualité excellente");
            if (absScore  >= 13)   successes.Add("Assiduité forte");
            if (presScore >= 9)    successes.Add("Présence régulière");
            string causeSucces = string.Join(" · ", successes.Take(2)).Length > 0
                ? string.Join(" · ", successes.Take(2)) : "Performance standard";

            var problems = new List<string>();
            if (prodPerc < 0.20)   problems.Add("Production très faible");
            else if (prodPerc < 0.40) problems.Add("Production faible");
            if (s.FreqRet > 40)    problems.Add("Retards fréquents");
            else if (s.AvgRet > 30) problems.Add("Retard prolongé");
            if (s.TauxAbs > 15)    problems.Add("Absence élevée");
            if (s.AvgPres < 6)     problems.Add("Présence insuffisante");
            if (s.CvProd  > 0.5)   problems.Add("Production instable");
            if (s.FreqOT  > 70)    problems.Add("Dépendance overtime");
            string causePb = string.Join(" · ", problems.Take(2)).Length > 0
                ? string.Join(" · ", problems.Take(2)) : "Productivité à améliorer";

            string niveauRisque = hasCritFailure || total < 28 ? "critique"
                : total < 43 || prodPerc < 0.20 ? "surveillance"
                : total < 58 ? "instable" : "stable";

            return new EmployeAnalyseDto
            {
                Matricule    = s.Matricule,
                Fonction     = s.Fonction,
                Equipe       = s.Equipe,
                Secteur      = s.Secteur,
                NbJours      = s.NbJours,
                AvgProd      = s.AvgProd,
                AvgPres      = s.AvgPres,
                AvgRet       = s.AvgRet,
                FreqRet      = s.FreqRet,
                TauxAbs      = s.TauxAbs,
                AvgOT        = s.AvgOT,
                FreqOT       = s.FreqOT,
                CvProd       = s.CvProd,
                IndProd      = indProd,
                ProdPct      = prodPct,
                ProdPerc     = prodPerc,
                Score        = total,
                Categorie    = categorie,
                NiveauRisque = niveauRisque,
                CauseSucces  = causeSucces,
                CausePb      = causePb,
                ScoreDetail  = new ScoreDetailDto
                {
                    Productivite = Rnd(prodScore, 1),
                    Stabilite    = Rnd(stabScore, 1),
                    AntiRetard   = Rnd(retScore, 1),
                    Assiduite    = Rnd(absScore, 1),
                    Presence     = Rnd(presScore, 1)
                }
            };
        }).OrderByDescending(e => e.Score).ToList();
    }

    // ── Analyse 6 : Indice de stabilité ──────────────────────────────────
    private StabiliteDto AnalyseStabilite(List<MergedRow> data)
    {
        var withRet = data.Where(HasRet).ToList();
        var present = data.Where(r => !IsAbs(r)).ToList();
        double cvProd = CV(data.Where(r => (r.Production ?? 0) > 0), r => r.Production);

        double global = Rnd(
            (1 - Math.Min(data.Count > 0 ? (double)data.Count(IsAbs) / data.Count : 0, 1)) * 30 +
            (1 - Math.Min(data.Count > 0 ? (double)withRet.Count     / data.Count : 0, 1)) * 30 +
            Math.Min(Avg(present.Where(r => (r.PresenceReelle ?? 0) > 0), r => r.PresenceReelle) / 8, 1) * 25 +
            (1 - Math.Min(cvProd, 1)) * 15, 1);

        return new StabiliteDto { Global = global };
    }

    // ═══════════════════════════════════════════════════════════════════
    //  INSIGHTS INTELLIGENTS
    // ═══════════════════════════════════════════════════════════════════

    private static List<InsightDto> GenerateInsights(KpisDto kpis, AnalysesDto analyses)
    {
        var insights = new List<InsightDto>();
        void Push(string type, string icon, string title, string msg, int priority)
            => insights.Add(new InsightDto { Type = type, Icon = icon, Title = title, Message = msg, Priority = priority });

        var ir = analyses.ImpactRetard;
        if (ir != null && ir.Perte > 5)
            Push("danger", "clock-fill", "Retards impactent la production",
                $"Un retard entraîne une baisse estimée de {ir.Perte}% de la production. Moyenne sans retard : {ir.ProdSansRetard:N0} unités — avec retard : {ir.ProdAvecRetard:N0} unités.", 1);

        if (kpis.Absence != null && kpis.Absence.Taux > 10)
        {
            var w = kpis.Absence.BySecteur.FirstOrDefault();
            Push("warning", "person-x-fill", "Taux d'absence critique (> 10 %)",
                $"Le taux global est de {kpis.Absence.Taux}%. Secteur le plus touché : {w?.Label ?? "—"} à {w?.Value ?? 0}%. {kpis.Absence.NjCount} absences non justifiées.", 2);
        }

        if (analyses.Equipes.Count >= 2)
        {
            var best  = analyses.Equipes[0];
            var worst = analyses.Equipes[^1];
            double diff = worst.AvgProd > 0 ? Rnd((best.AvgProd - worst.AvgProd) / worst.AvgProd * 100, 1) : 0;
            if (diff > 5)
                Push("success", "trophy-fill", $"Équipe {best.Label} — meilleure performance",
                    $"L'équipe {best.Label} surpasse {worst.Label} de {diff}% (avg: {best.AvgProd:N0} vs {worst.AvgProd:N0} unités).", 3);
        }

        var topOT = kpis.Overtime?.BySecteur.FirstOrDefault();
        if (topOT != null && topOT.Value > 0)
            Push("info", "lightning-charge-fill", "Dépendance heures supplémentaires",
                $"Le secteur {topOT.Label} cumule {topOT.Value:N0}h d'overtime. Cela signale un sous-effectif potentiel.", 4);

        if (ir != null && ir.SeuilCritique > 0)
            Push("warning", "exclamation-triangle-fill", $"Seuil critique de retard : {ir.SeuilCritique} min",
                $"Au-delà de {ir.SeuilCritique} min de retard, un employé se retrouve dans les 25% les moins productifs.", 3);

        var highRetEquipe = kpis.Retard?.ByEquipe.FirstOrDefault(e => e.Value > 30);
        if (highRetEquipe != null)
            Push("danger", "clock-history", $"Retard critique — Équipe {highRetEquipe.Label}",
                $"L'équipe {highRetEquipe.Label} présente un retard moyen de {highRetEquipe.Value} min (seuil : 30 min).", 2);

        int nbEmployees = kpis.Production?.NbEmployees ?? 1;
        if (kpis.Absence != null && kpis.Absence.NjCount > 0)
        {
            double pctNJ = Rnd((double)kpis.Absence.NjCount / Math.Max(nbEmployees, 1), 1);
            if (pctNJ > 1)
                Push("warning", "dash-circle-fill", "Absences non justifiées",
                    $"{kpis.Absence.NjCount} absences non justifiées (durée moy. : {kpis.Absence.DureeNjMoy}h).", 3);
        }

        if (analyses.Secteurs.Count > 0)
        {
            var stable = analyses.Secteurs.OrderByDescending(s => s.Stabilite).First();
            Push("success", "shield-check", $"Secteur {stable.Label} — indice de stabilité {stable.Stabilite}/100",
                $"Faible taux d'absence ({stable.TauxAbsence}%), retard contenu ({stable.RetardMoy} min) et production régulière.", 5);
        }

        if (analyses.Employes.Count > 0)
        {
            var top = analyses.Employes[0];
            Push("success", "star-fill", $"Top performer : Matricule {top.Matricule}",
                $"{top.Fonction} — Équipe {top.Equipe}. Score {top.Score}/100. Production moy. {top.AvgProd:N0} u, présence {top.AvgPres}h/j, {top.TauxAbs}% d'absence.", 4);
        }

        var monthly = analyses.Temporel?.Monthly;
        if (monthly != null && monthly.Count >= 3)
        {
            var last3  = monthly.TakeLast(3).ToList();
            double trend = last3[2].Production - last3[0].Production;
            double pct   = last3[0].Production > 0 ? Rnd(Math.Abs(trend / last3[0].Production) * 100, 1) : 0;
            if (pct > 5)
                Push(trend > 0 ? "success" : "danger",
                    trend > 0 ? "graph-up-arrow" : "graph-down-arrow",
                    $"Tendance production {(trend > 0 ? "en hausse" : "en baisse")} ({pct}%)",
                    $"La production a {(trend > 0 ? "progressé" : "reculé")} de {pct}% entre {last3[0].Label} et {last3[2].Label}.", 2);
        }

        var sousPerfList = analyses.Employes.Where(e => e.IndProd < 0.70).ToList();
        if (sousPerfList.Count > 0)
        {
            double pctSP = Rnd((double)sousPerfList.Count / Math.Max(analyses.Employes.Count, 1) * 100, 1);
            Push("danger", "exclamation-octagon-fill", $"{sousPerfList.Count} employé(s) en sous-performance production",
                $"{pctSP}% des employés produisent moins de 70% de la moyenne de leur secteur. " +
                $"Matricules : {string.Join(", ", sousPerfList.Take(5).Select(e => e.Matricule))}{(sousPerfList.Count > 5 ? "…" : "")}.", 1);
        }

        if (analyses.Employes.Count > 2)
        {
            var bySect = analyses.Employes.GroupBy(e => e.Secteur.Length > 0 ? e.Secteur : "N/A")
                .Where(g => g.Count() >= 2)
                .Select(g => new { Sect = g.Key, Ecart = Rnd((g.Max(e => e.IndProd) - g.Min(e => e.IndProd)) * 100, 1) })
                .Where(x => x.Ecart > 50)
                .OrderByDescending(x => x.Ecart)
                .FirstOrDefault();
            if (bySect != null)
                Push("warning", "arrows-expand", $"Écart de productivité élevé — Secteur {bySect.Sect}",
                    $"Dans le secteur {bySect.Sect}, l'écart de productivité entre le meilleur et le moins bon est de {bySect.Ecart}%.", 2);
        }

        var elites = analyses.Employes.Where(e => e.Categorie == "elite").ToList();
        if (elites.Count > 0)
            Push("success", "award-fill", $"{elites.Count} employé(s) Élite détecté(s)",
                $"{Rnd((double)elites.Count / Math.Max(analyses.Employes.Count, 1) * 100, 1)}% des employés dépassent 120% de la moyenne productive.", 5);

        return insights.OrderBy(i => i.Priority).ToList();
    }
}
