using System.Data;
using backendVFinale.Config;
using backendVFinale.DTOs.Diagnostic;
using backendVFinale.Models.Pointage;
using backendVFinale.Repositories.Interfaces;
using Microsoft.Data.SqlClient;

namespace backendVFinale.Repositories.Implementations;

public class PointageRepository(GmdOptions opts, ILogger<PointageRepository> logger)
    : IPointageRepository
{
    private readonly string _conn = opts.PointageConn;

    public async Task<Dictionary<string, PointageRow>> FetchAsync(string startDate, string endDate)
    {
        const string sql = @"
            SELECT
                per.P_MAT                                   AS Matricule,
                per.P_NOM                                   AS Nom,
                per.P_PRE                                   AS Prenom,
                per.P_UN2                                   AS DEPT,
                CAST(sta.ST_DAT AS DATE)                    AS Date,
                sta.ST_ACT                                  AS Activite,
                sta.ST_HSR  * 24                            AS OvertimeHours,
                sta.ST_PRR  * 24                            AS PresenceReelle,
                CASE WHEN sta.ST_EN1 IS NULL THEN NULL
                     ELSE sta.ST_RET * 24 * 60 END          AS RetardBrutMin,
                CASE WHEN sta.ST_EN1 IS NULL THEN NULL
                     WHEN (sta.ST_RET * 24 * 60) <= 15 THEN 0
                     ELSE (sta.ST_RET * 24 * 60) - 15 END  AS RetardMetierMin,
                CASE WHEN sta.ST_EN1 IS NULL THEN 1 ELSE 0 END AS IsAbsent,
                sta.ST_ANJ                                  AS AbsNonJustifiee,
                CASE WHEN sta.ST_DURANJ = 0 THEN NULL
                     ELSE sta.ST_DURANJ * 24 END            AS DureeAbsNonJustifiee,
                sta.ST_EN1 AS Entree1, sta.ST_SO1 AS Sortie1,
                sta.ST_EN2 AS Entree2, sta.ST_SO2 AS Sortie2
            FROM TGPSTA sta
            LEFT JOIN TGPPER per ON sta.ST_MAT = per.P_MAT
            WHERE per.P_MAT IS NOT NULL
              AND sta.ST_DAT >= @startDate
              AND sta.ST_DAT <= @endDate
            ORDER BY sta.ST_DAT ASC;";

        var map = new Dictionary<string, PointageRow>(StringComparer.OrdinalIgnoreCase);

        using var conn = new SqlConnection(_conn);
        await conn.OpenAsync();
        using var cmd = new SqlCommand(sql, conn) { CommandTimeout = 120 };
        cmd.Parameters.Add(new SqlParameter("@startDate", SqlDbType.Date) { Value = DateTime.Parse(startDate) });
        cmd.Parameters.Add(new SqlParameter("@endDate",   SqlDbType.Date) { Value = DateTime.Parse(endDate)   });

        using var reader = await cmd.ExecuteReaderAsync();
        while (await reader.ReadAsync())
        {
            string mat  = reader.IsDBNull(0) ? "" : ProductionRepository.Normalize(reader.GetString(0));
            string date = reader.IsDBNull(4) ? "" : ((DateTime)reader[4]).ToString("yyyy-MM-dd");
            string key  = $"{mat}|{date}";

            if (!map.ContainsKey(key))
            {
                map[key] = new PointageRow
                {
                    Nom                  = reader.IsDBNull(1)  ? null : reader.GetString(1),
                    Prenom               = reader.IsDBNull(2)  ? null : reader.GetString(2),
                    DEPT                 = reader.IsDBNull(3)  ? null : reader.GetString(3),
                    Activite             = reader.IsDBNull(5)  ? null : reader.GetString(5),
                    OvertimeHours        = reader.IsDBNull(6)  ? null : ToDouble(reader[6]),
                    PresenceReelle       = reader.IsDBNull(7)  ? null : ToDouble(reader[7]),
                    RetardBrutMin        = reader.IsDBNull(8)  ? null : ToDouble(reader[8]),
                    RetardMetierMin      = reader.IsDBNull(9)  ? null : ToDouble(reader[9]),
                    IsAbsent             = !reader.IsDBNull(10) && Convert.ToInt32(reader[10]) == 1,
                    AbsNonJustifiee      = reader.IsDBNull(11) ? null : ToDouble(reader[11]),
                    DureeAbsNonJustifiee = reader.IsDBNull(12) ? null : ToDouble(reader[12]),
                    Entree1              = reader.IsDBNull(13) ? null : TimeToHours(reader[13]),
                    Sortie1              = reader.IsDBNull(14) ? null : TimeToHours(reader[14]),
                    Entree2              = reader.IsDBNull(15) ? null : TimeToHours(reader[15]),
                    Sortie2              = reader.IsDBNull(16) ? null : TimeToHours(reader[16]),
                };
            }
        }

        logger.LogInformation("Pointage: {N} entrées uniques (clé Matricule|Date)", map.Count);
        return map;
    }

    public async Task<List<string>> GetDepartementsAsync()
    {
        var result = new List<string>();
        using var conn = new SqlConnection(_conn);
        await conn.OpenAsync();
        using var cmd = new SqlCommand(
            "SELECT DISTINCT P_UN2 FROM TGPPER WHERE P_UN2 IS NOT NULL ORDER BY P_UN2", conn)
        { CommandTimeout = 30 };
        using var r = await cmd.ExecuteReaderAsync();
        while (await r.ReadAsync())
            if (!r.IsDBNull(0)) result.Add(r.GetString(0));
        return result;
    }

    public async Task<List<DiagnosticSampleDto>> GetDiagnosticSampleAsync()
    {
        const string sql = @"
            SELECT TOP 10
                sta.ST_MAT AS Matricule,
                per.P_MAT  AS P_MAT,
                CAST(sta.ST_DAT AS DATE) AS Date
            FROM TGPSTA sta
            LEFT JOIN TGPPER per ON sta.ST_MAT = per.P_MAT
            WHERE per.P_MAT IS NOT NULL
            ORDER BY sta.ST_DAT DESC";

        var result = new List<DiagnosticSampleDto>();
        try
        {
            using var conn = new SqlConnection(_conn);
            await conn.OpenAsync();
            using var cmd = new SqlCommand(sql, conn) { CommandTimeout = 15 };
            using var r   = await cmd.ExecuteReaderAsync();

            while (await r.ReadAsync())
            {
                var mat = r.IsDBNull(1) ? null : r.GetString(1);
                result.Add(new DiagnosticSampleDto
                {
                    Matricule = mat,
                    Date      = r.IsDBNull(2) ? null : ((DateTime)r[2]).ToString("yyyy-MM-dd"),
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

    // ── Helpers de conversion ──────────────────────────────────────────────

    private static double? ToDouble(object val) => val switch
    {
        double d    => d,
        float f     => (double)f,
        decimal dec => (double)dec,
        int i       => (double)i,
        long l      => (double)l,
        string s    => double.TryParse(s,
                           System.Globalization.NumberStyles.Any,
                           System.Globalization.CultureInfo.InvariantCulture, out double r) ? r : null,
        _           => null
    };

    private static double? TimeToHours(object val) => val switch
    {
        TimeSpan ts => ts.TotalHours,
        double d    => d * 24,
        float f     => f * 24,
        decimal dec => (double)dec * 24,
        string s    => TimeSpan.TryParse(s, out var ts2) ? ts2.TotalHours : null,
        _           => null
    };
}
