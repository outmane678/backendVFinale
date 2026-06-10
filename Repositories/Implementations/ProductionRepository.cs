using System.Data;
using backendVFinale.Config;
using backendVFinale.DTOs.Diagnostic;
using backendVFinale.DTOs.Merged;
using backendVFinale.Models.Production;
using backendVFinale.Repositories.Interfaces;
using Microsoft.Data.SqlClient;

namespace backendVFinale.Repositories.Implementations;

public class ProductionRepository(GmdOptions opts, ILogger<ProductionRepository> logger)
    : IProductionRepository
{
    private readonly string _conn = opts.ProductionConn;

    public async Task<List<ProductionRow>> FetchAsync(string startDate, string endDate)
    {
        // ── CTE rebuts : somme des quantités rebut par Fabrication_ID ───────
        // ── CTE refs   : somme de TOUTES les références (ref 1–5) par Fabrication_ID
        // ── TRS calculé directement dans SQL pour éviter les divisions par zéro
        const string sql = @"
            WITH cte_rebut AS (
                SELECT Fabrication_ID,
                       SUM(Quantite_Rebut) AS QuantiteRebut
                FROM   FACT_FAB_REBUT
                GROUP  BY Fabrication_ID
            ),
            cte_prod AS (
                SELECT Fabrication_ID,
                       SUM(ISNULL(Quantite_Produite, 0)) AS TotalProd
                FROM   FACT_FAB_REFERENCE
                GROUP  BY Fabrication_ID
            )
            SELECT
                CAST(f.Date_Cpt AS DATE)                                        AS Date,
                m.Matricule,
                m.Fonction,
                ISNULL(cp.TotalProd, 0)                                         AS Production,
                f.Equipe,
                f.Secteur_Code                                                  AS Secteur_Source,
                s.Activite_Code                                                 AS Activite_Code,
                f.source_id                                                     AS source_id,
                p.UAP,
                -- temps fabrication
                f.TFONCT,
                f.TPPAN,
                f.NB_Pannes,
                f.NB_Operateur,
                ISNULL(f.Objectif, p.Objectif)                                 AS Objectif,
                f.Chafab,
                -- référentiel PDC / gamme
                p.Objectif                                                      AS Objectif_PDC,
                g.CADENCE,
                g.PROJET,
                -- superviseur
                sv.Nom_Prenom                                                   AS Superviseur,
                -- TRS calculé en SQL
                CASE
                    WHEN ISNULL(f.TFONCT,0) + ISNULL(f.TPPAN,0)
                         + ISNULL(f.TDNET,0) + ISNULL(f.TDREU,0)
                         + ISNULL(f.TDPAU,0) + ISNULL(f.TDSCH,0)
                         + ISNULL(f.TDMET,0) + ISNULL(f.TDMAP,0)
                         + ISNULL(f.TDMAI,0) > 0
                    THEN f.TFONCT / (
                           ISNULL(f.TFONCT,0) + ISNULL(f.TPPAN,0)
                         + ISNULL(f.TDNET,0)  + ISNULL(f.TDREU,0)
                         + ISNULL(f.TDPAU,0)  + ISNULL(f.TDSCH,0)
                         + ISNULL(f.TDMET,0)  + ISNULL(f.TDMAP,0)
                         + ISNULL(f.TDMAI,0)) * 100.0
                    ELSE NULL
                END                                                             AS TRS,
                -- rebuts
                ISNULL(rb.QuantiteRebut, 0)                                     AS QuantiteRebut,
                CASE
                    WHEN ISNULL(cp.TotalProd, 0) > 0
                    THEN ISNULL(rb.QuantiteRebut, 0) / cp.TotalProd * 100.0
                    ELSE NULL
                END                                                             AS TauxRebut
            FROM  FACT_FABRICATION     f
            JOIN  FACT_FAB_MOD         m  ON f.Fabrication_ID = m.Fabrication_ID
            LEFT  JOIN cte_prod        cp ON f.Fabrication_ID = cp.Fabrication_ID
            LEFT  JOIN cte_rebut       rb ON f.Fabrication_ID = rb.Fabrication_ID
            LEFT  JOIN DIM_SECTEUR     s  ON f.Secteur_Code   = s.Secteur_Code
            LEFT  JOIN DIM_PDC         p  ON f.PDC_ID         = p.PDC_ID
            LEFT  JOIN DIM_GAMME       g  ON f.Gamme_ID       = g.Gamme_ID
            LEFT  JOIN DIM_SUPERVISEUR sv ON f.Superviseur_ID = sv.Superviseur_ID
            WHERE m.Matricule IS NOT NULL
              AND m.Fonction IN ('OPERATEUR','REGLEUR')
              AND f.Date_Cpt >= @startDate
              AND f.Date_Cpt <= @endDate
            ORDER BY f.Date_Cpt ASC;";

        var rows = new List<ProductionRow>();

        using var conn = new SqlConnection(_conn);
        await conn.OpenAsync();
        using var cmd = new SqlCommand(sql, conn) { CommandTimeout = 180 };
        cmd.Parameters.Add(new SqlParameter("@startDate", SqlDbType.Date) { Value = DateTime.Parse(startDate) });
        cmd.Parameters.Add(new SqlParameter("@endDate",   SqlDbType.Date) { Value = DateTime.Parse(endDate)   });

        using var reader = await cmd.ExecuteReaderAsync();
        while (await reader.ReadAsync())
        {
            rows.Add(new ProductionRow(
                Date          : reader.IsDBNull(0)  ? "" : ((DateTime)reader[0]).ToString("yyyy-MM-dd"),
                Matricule     : reader.IsDBNull(1)  ? "" : Normalize(reader.GetString(1)),
                Fonction      : reader.IsDBNull(2)  ? "" : reader.GetString(2),
                Production    : reader.IsDBNull(3)  ? 0  : Convert.ToDouble(reader[3]),
                Equipe        : reader.IsDBNull(4)  ? "" : reader.GetString(4),
                SecteurSource : reader.IsDBNull(5)  ? "" : reader.GetString(5),
                ActiviteCode  : reader.IsDBNull(6)  ? null : reader.GetString(6),
                SourceId      : reader.IsDBNull(7)  ? null : Convert.ToInt32(reader[7]),
                UAP           : reader.IsDBNull(8)  ? null : reader.GetString(8),
                Tfonct        : reader.IsDBNull(9)  ? null : Convert.ToDouble(reader[9]),
                Tppan         : reader.IsDBNull(10) ? null : Convert.ToDouble(reader[10]),
                NbPannes      : reader.IsDBNull(11) ? null : Convert.ToDouble(reader[11]),
                NbOperateur   : reader.IsDBNull(12) ? null : Convert.ToDouble(reader[12]),
                Objectif      : reader.IsDBNull(13) ? null : Convert.ToDouble(reader[13]),
                Chafab        : reader.IsDBNull(14) ? null : Convert.ToDouble(reader[14]),
                ObjectifPdc   : reader.IsDBNull(15) ? null : Convert.ToDouble(reader[15]),
                Cadence       : reader.IsDBNull(16) ? null : Convert.ToDouble(reader[16]),
                Projet        : reader.IsDBNull(17) ? null : reader.GetString(17),
                Superviseur   : reader.IsDBNull(18) ? null : reader.GetString(18),
                Trs           : reader.IsDBNull(19) ? null : Convert.ToDouble(reader[19]),
                QuantiteRebut : reader.IsDBNull(20) ? null : Convert.ToDouble(reader[20]),
                TauxRebut     : reader.IsDBNull(21) ? null : Convert.ToDouble(reader[21])
            ));
        }

        logger.LogInformation("Production: {N} enregistrements chargés", rows.Count);
        return rows;
    }

    public async Task<MergedFiltersDto> GetFilterValuesAsync()
    {
        const string sqlFilters = @"
            SELECT DISTINCT f.Equipe, f.Secteur_Code AS Secteur_Source, m.Fonction, p.UAP,
                            sv.Nom_Prenom AS Superviseur
            FROM FACT_FABRICATION f
            JOIN  FACT_FAB_MOD m ON f.Fabrication_ID = m.Fabrication_ID
            LEFT JOIN DIM_PDC  p ON f.PDC_ID = p.PDC_ID
            LEFT JOIN DIM_SUPERVISEUR sv ON f.Superviseur_ID = sv.Superviseur_ID
            WHERE m.Fonction IN ('OPERATEUR','REGLEUR')
              AND f.Equipe IS NOT NULL
            ORDER BY f.Equipe, f.Secteur_Code, m.Fonction, p.UAP;";

        const string sqlActivites = @"
            SELECT Activite_Code, Activite_Libelle
            FROM DIM_ACTIVITE
            ORDER BY Activite_Code;";  

        var equipes      = new HashSet<string>();
        var fonctions    = new HashSet<string>();
        var uaps         = new HashSet<string>();
        var secteurs     = new HashSet<string>();
        var superviseurs = new HashSet<string>();

        using var conn = new SqlConnection(_conn);
        await conn.OpenAsync();

        using (var cmd = new SqlCommand(sqlFilters, conn) { CommandTimeout = 60 })
        using (var r   = await cmd.ExecuteReaderAsync())
        {
            while (await r.ReadAsync())
            {
                if (!r.IsDBNull(0)) equipes.Add(r.GetString(0));
                if (!r.IsDBNull(1)) secteurs.Add(r.GetString(1));
                if (!r.IsDBNull(2)) fonctions.Add(r.GetString(2));
                if (!r.IsDBNull(3)) uaps.Add(r.GetString(3));
                if (!r.IsDBNull(4)) superviseurs.Add(r.GetString(4));
            }
        }

        var activites = new List<ActiviteOptionDto>();
        using (var cmd2 = new SqlCommand(sqlActivites, conn) { CommandTimeout = 30 })
        using (var r2   = await cmd2.ExecuteReaderAsync())
        {
            while (await r2.ReadAsync())
                if (!r2.IsDBNull(0))
                    activites.Add(new ActiviteOptionDto(
                        r2.GetString(0),
                        r2.IsDBNull(1) ? r2.GetString(0) : r2.GetString(1)));
        }

        return new MergedFiltersDto
        {
            Equipes      = [.. equipes.Order()],
            Fonctions    = [.. fonctions.Order()],
            Uaps         = [.. uaps.Order()],
            Secteurs     = [.. secteurs.Order()],
            Superviseurs = [.. superviseurs.Order()],
            Activites    = activites,
        };
    }

    public async Task<List<DiagnosticSampleDto>> GetDiagnosticSampleAsync()
    {
        const string sql = @"
            SELECT TOP 10 m.Matricule, CAST(f.Date_Cpt AS DATE) AS Date
            FROM FACT_FAB_MOD m
            JOIN FACT_FABRICATION f ON f.Fabrication_ID = m.Fabrication_ID
            ORDER BY f.Date_Cpt DESC";

        var result = new List<DiagnosticSampleDto>();
        try
        {
            using var conn = new SqlConnection(_conn);
            await conn.OpenAsync();
            using var cmd = new SqlCommand(sql, conn) { CommandTimeout = 15 };
            using var r   = await cmd.ExecuteReaderAsync();

            while (await r.ReadAsync())
            {
                var mat = r.IsDBNull(0) ? null : r.GetString(0);
                result.Add(new DiagnosticSampleDto
                {
                    Matricule = mat,
                    Date      = r.IsDBNull(1) ? null : ((DateTime)r[1]).ToString("yyyy-MM-dd"),
                    Length    = mat?.Length ?? 0
                });
            }
        }
        catch (Exception ex)
        {
            result.Add(new DiagnosticSampleDto { Error = ex.Message });
        }

        return result;
    }

    /// <summary>Normalise un matricule : supprime espaces et zéros de tête ("04116" → "4116").</summary>
    internal static string Normalize(string mat)
    {
        mat = mat.Trim();
        return int.TryParse(mat, out int n) ? n.ToString() : mat;
    }
}
