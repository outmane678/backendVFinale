using System.Data;
using backendVFinale.Config;
using backendVFinale.DTOs.Merged;
using backendVFinale.DTOs.Snapshot;
using backendVFinale.Models.Pointage;
using backendVFinale.Repositories.Interfaces;
using Microsoft.Data.SqlClient;

namespace backendVFinale.Repositories.Implementations;

public class SnapshotRepository(GmdOptions opts, ILogger<SnapshotRepository> logger)
    : ISnapshotRepository
{
    private readonly string _conn = opts.ProductionConn;

    // ─────────────────────────────────────────────────────────────────────
    //  DDL
    // ─────────────────────────────────────────────────────────────────────
    public async Task EnsureTablesAsync()
    {
        using var conn = new SqlConnection(_conn);
        await conn.OpenAsync();

        await ExecAsync(conn, @"
            IF NOT EXISTS (SELECT * FROM sys.tables WHERE name = 'SnapshotMeta')
            BEGIN
                CREATE TABLE SnapshotMeta (
                    Id          INT PRIMARY KEY DEFAULT 1,
                    LastBuildAt DATETIME2      NULL,
                    [RowCount]  INT            DEFAULT 0,
                    DurationMs  INT            DEFAULT 0,
                    Status      NVARCHAR(20)   DEFAULT 'empty'
                );
                INSERT INTO SnapshotMeta (Id) VALUES (1);
            END");

        await ExecAsync(conn, @"
            IF NOT EXISTS (SELECT * FROM sys.tables WHERE name = 'MergedDataSnapshot')
            BEGIN
                CREATE TABLE MergedDataSnapshot (
                    Id                      INT IDENTITY(1,1) PRIMARY KEY,
                    Date                    DATE            NULL,
                    Matricule               NVARCHAR(50)    NULL,
                    Fonction                NVARCHAR(50)    NULL,
                    Production              FLOAT           NULL,
                    Equipe                  NVARCHAR(50)    NULL,
                    Secteur_Source          NVARCHAR(100)   NULL,
                    UAP                     NVARCHAR(50)    NULL,
                    Nom                     NVARCHAR(100)   NULL,
                    Prenom                  NVARCHAR(100)   NULL,
                    DEPT                    NVARCHAR(100)   NULL,
                    Activite                NVARCHAR(50)    NULL,
                    Presence_Reelle         FLOAT           NULL,
                    OvertimeHours           FLOAT           NULL,
                    Retard_Brut_Min         FLOAT           NULL,
                    Retard_Metier_Min       FLOAT           NULL,
                    Is_Absent               BIT             NULL,
                    Abs_Non_Justifiee       FLOAT           NULL,
                    Duree_Abs_Non_Justifiee FLOAT           NULL,
                    Entree_1                FLOAT           NULL,
                    Sortie_1                FLOAT           NULL,
                    Entree_2                FLOAT           NULL,
                    Sortie_2                FLOAT           NULL,
                    Tfonct                  FLOAT           NULL,
                    Tppan                   FLOAT           NULL,
                    NbPannes                FLOAT           NULL,
                    NbOperateur             FLOAT           NULL,
                    Objectif                FLOAT           NULL,
                    ObjectifPdc             FLOAT           NULL,
                    Cadence                 FLOAT           NULL,
                    Projet                  NVARCHAR(100)   NULL,
                    Superviseur             NVARCHAR(255)   NULL,
                    TRS                     FLOAT           NULL,
                    QuantiteRebut           FLOAT           NULL,
                    TauxRebut               FLOAT           NULL,
                    Chafab                  FLOAT           NULL,
                    Activite_Code           NVARCHAR(10)    NULL,
                    source_id               INT             NULL
                );
                CREATE NONCLUSTERED INDEX IX_Snap_Date      ON MergedDataSnapshot (Date);
                CREATE NONCLUSTERED INDEX IX_Snap_Equipe    ON MergedDataSnapshot (Equipe);
                CREATE NONCLUSTERED INDEX IX_Snap_Fonction  ON MergedDataSnapshot (Fonction);
                CREATE NONCLUSTERED INDEX IX_Snap_UAP       ON MergedDataSnapshot (UAP);
                CREATE NONCLUSTERED INDEX IX_Snap_Matricule ON MergedDataSnapshot (Matricule);
            END");

        // ── ALTER TABLE pour les tables existantes (ajout des nouvelles colonnes) ───────────
        var alterCols = new (string Col, string Type)[]
        {
            ("Tfonct",      "FLOAT"),
            ("Tppan",       "FLOAT"),
            ("NbPannes",    "FLOAT"),
            ("NbOperateur", "FLOAT"),
            ("Objectif",    "FLOAT"),
            ("ObjectifPdc", "FLOAT"),
            ("Cadence",     "FLOAT"),
            ("Projet",      "NVARCHAR(100)"),
            ("Superviseur", "NVARCHAR(255)"),
            ("TRS",         "FLOAT"),
            ("QuantiteRebut", "FLOAT"),
            ("TauxRebut",   "FLOAT"),
            ("Chafab",      "FLOAT"),
            ("Activite_Code", "NVARCHAR(10)"),
            ("source_id",    "INT"),
        };
        foreach (var (col, type) in alterCols)
        {
            await ExecAsync(conn, $"""
                IF NOT EXISTS (
                    SELECT 1 FROM sys.columns
                    WHERE object_id = OBJECT_ID('MergedDataSnapshot') AND name = '{col}'
                )
                    ALTER TABLE MergedDataSnapshot ADD [{col}] {type} NULL;
                """);
        }

        logger.LogDebug("Tables snapshot vérifiées.");
    }

    // ─────────────────────────────────────────────────────────────────────
    //  Statut
    // ─────────────────────────────────────────────────────────────────────
    public async Task<SnapshotStatusDto?> GetStatusAsync()
    {
        using var conn = new SqlConnection(_conn);
        await conn.OpenAsync();
        using var cmd = new SqlCommand(
            "SELECT LastBuildAt, [RowCount], DurationMs, Status FROM SnapshotMeta WHERE Id = 1", conn);
        using var r = await cmd.ExecuteReaderAsync();
        if (!await r.ReadAsync()) return null;

        return new SnapshotStatusDto
        {
            LastBuildAt = r.IsDBNull(0) ? null : r.GetDateTime(0).ToString("o"),
            RowCount    = r.IsDBNull(1) ? 0    : r.GetInt32(1),
            DurationMs  = r.IsDBNull(2) ? 0    : r.GetInt32(2),
            Status      = r.IsDBNull(3) ? "empty" : r.GetString(3)
        };
    }

    public async Task SetStatusAsync(string status)
    {
        using var conn = new SqlConnection(_conn);
        await conn.OpenAsync();
        await ExecAsync(conn, $"UPDATE SnapshotMeta SET Status = '{status}' WHERE Id = 1");
    }

    public async Task SetReadyAsync(int rowCount, long durationMs)
    {
        using var conn = new SqlConnection(_conn);
        await conn.OpenAsync();
        await ExecAsync(conn, $@"
            UPDATE SnapshotMeta
            SET Status = 'ready', [RowCount] = {rowCount},
                DurationMs = {durationMs}, LastBuildAt = GETDATE()
            WHERE Id = 1");
    }

    // ─────────────────────────────────────────────────────────────────────
    //  Écriture
    // ─────────────────────────────────────────────────────────────────────
    public async Task TruncateAsync()
    {
        using var conn = new SqlConnection(_conn);
        await conn.OpenAsync();
        await ExecAsync(conn, "TRUNCATE TABLE MergedDataSnapshot");
    }

    public async Task BulkInsertAsync(List<MergedRow> rows)
    {
        if (rows.Count == 0) return;

        var dt = BuildDataTable(rows);

        using var conn = new SqlConnection(_conn);
        await conn.OpenAsync();
        using var bulk = new SqlBulkCopy(conn)
        {
            DestinationTableName = "MergedDataSnapshot",
            BatchSize            = 5000,
            BulkCopyTimeout      = 300
        };
        MapColumns(bulk);
        await bulk.WriteToServerAsync(dt);
        logger.LogDebug("BulkInsert: {N} lignes insérées dans MergedDataSnapshot", rows.Count);
    }

    // ─────────────────────────────────────────────────────────────────────
    //  Lecture paginée
    // ─────────────────────────────────────────────────────────────────────
    public async Task<(List<MergedDataRowDto> Data, int TotalRows)> ReadPaginatedAsync(MergedDataFilterDto filters)
    {
        int limit  = filters.Limit; // 0 = all rows
        int page   = Math.Max(1, filters.Page);
        int offset = limit > 0 ? (page - 1) * limit : 0;

        var (where, parms) = BuildWhere(filters);

        var fetchClause = limit > 0
            ? $"ORDER BY Date ASC, Matricule ASC OFFSET {offset} ROWS FETCH NEXT {limit} ROWS ONLY"
            : "ORDER BY Date ASC, Matricule ASC";

        var countSql = $"SELECT COUNT(*) FROM MergedDataSnapshot WHERE {where}";
        var dataSql  = $@"
            SELECT CONVERT(VARCHAR(10), Date, 23) AS Date,
                   Matricule, Fonction, Production, Equipe, Secteur_Source, UAP,
                   Nom, Prenom, DEPT, Activite,
                   Presence_Reelle, OvertimeHours, Retard_Brut_Min, Retard_Metier_Min,
                   CAST(Is_Absent AS INT) AS Is_Absent,
                   Abs_Non_Justifiee, Duree_Abs_Non_Justifiee,
                   Entree_1, Sortie_1, Entree_2, Sortie_2,
                   Tfonct, Tppan, NbPannes, NbOperateur, COALESCE(Objectif, ObjectifPdc) AS Objectif, ObjectifPdc,
                   Cadence, Projet, Superviseur, TRS, QuantiteRebut, TauxRebut, Chafab,
                   Activite_Code, source_id
            FROM MergedDataSnapshot
            WHERE {where}
            {fetchClause}";

        using var conn = new SqlConnection(_conn);
        await conn.OpenAsync();

        using var countCmd = new SqlCommand(countSql, conn) { CommandTimeout = 60 };
        foreach (var p in parms) countCmd.Parameters.Add(Clone(p));
        int totalRows = Convert.ToInt32(await countCmd.ExecuteScalarAsync());

        var data = new List<MergedDataRowDto>();
        using var dataCmd = new SqlCommand(dataSql, conn) { CommandTimeout = 60 };
        foreach (var p in parms) dataCmd.Parameters.Add(Clone(p));
        using var reader = await dataCmd.ExecuteReaderAsync();
        while (await reader.ReadAsync())
            data.Add(MapRow(reader));

        return (data, totalRows);
    }

    // ─────────────────────────────────────────────────────────────────────
    //  Stats agrégées
    // ─────────────────────────────────────────────────────────────────────
    public async Task<MergedStatsDto> GetStatsAsync(MergedDataFilterDto filters)
    {
        var (where, parms) = BuildWhere(filters);

        string sql = $@"
            SELECT
                COUNT(*)                                                 AS TotalRecords,
                ISNULL(SUM(Production), 0)                               AS TotalProduction,
                SUM(CASE WHEN Fonction = 'OPERATEUR' THEN 1 ELSE 0 END) AS CountOperateur,
                SUM(CASE WHEN Fonction = 'REGLEUR'   THEN 1 ELSE 0 END) AS CountRegleur,
                SUM(CASE WHEN Is_Absent = 1          THEN 1 ELSE 0 END) AS AbsentCount,
                SUM(CASE WHEN Nom IS NOT NULL        THEN 1 ELSE 0 END) AS WithPointage,
                SUM(CASE WHEN Retard_Metier_Min > 0  THEN 1 ELSE 0 END) AS RetardCount,
                CASE WHEN SUM(CASE WHEN Retard_Metier_Min IS NOT NULL AND Nom IS NOT NULL THEN 1 ELSE 0 END) > 0
                     THEN AVG(CASE WHEN Retard_Metier_Min IS NOT NULL AND Nom IS NOT NULL THEN Retard_Metier_Min END)
                     ELSE 0 END                                          AS AvgRetardMetier,
                CASE WHEN SUM(CASE WHEN Nom IS NOT NULL THEN 1 ELSE 0 END) > 0
                     THEN CAST(SUM(CASE WHEN Is_Absent = 1 THEN 1 ELSE 0 END) AS FLOAT)
                          / SUM(CASE WHEN Nom IS NOT NULL THEN 1 ELSE 0 END) * 100
                     ELSE 0 END                                          AS TauxAbsence,
                CASE WHEN SUM(CASE WHEN Nom IS NOT NULL THEN 1 ELSE 0 END) > 0
                     THEN AVG(CASE WHEN Nom IS NOT NULL THEN Presence_Reelle END)
                     ELSE 0 END                                          AS AvgPresenceReelle,
                -- nouvelles stats production
                ISNULL(AVG(CASE WHEN TRS > 0 THEN TRS END), 0)          AS AvgTrs,
                ISNULL(SUM(QuantiteRebut), 0)                            AS TotalQuantiteRebut,
                ISNULL(AVG(CASE WHEN TauxRebut > 0 THEN TauxRebut END), 0) AS AvgTauxRebut,
                CASE WHEN SUM(CASE WHEN COALESCE(Objectif, ObjectifPdc) > 0 THEN 1 ELSE 0 END) > 0
                     THEN AVG(CASE WHEN COALESCE(Objectif, ObjectifPdc) > 0
                              THEN CAST(Production AS FLOAT) / COALESCE(Objectif, ObjectifPdc) * 100 END)
                     ELSE 0 END                                          AS AvgPerformance,
                ISNULL(SUM(NbPannes), 0)                                 AS TotalPannes
            FROM MergedDataSnapshot WHERE {where}";

        using var conn = new SqlConnection(_conn);
        await conn.OpenAsync();
        using var cmd = new SqlCommand(sql, conn) { CommandTimeout = 60 };
        foreach (var p in parms) cmd.Parameters.Add(Clone(p));
        using var r = await cmd.ExecuteReaderAsync();
        if (!await r.ReadAsync()) return new MergedStatsDto();

        return new MergedStatsDto
        {
            TotalRecords      = r.IsDBNull(0) ? 0 : r.GetInt32(0),
            TotalProduction   = r.IsDBNull(1) ? 0 : Convert.ToInt64(r[1]),
            CountOperateur    = r.IsDBNull(2) ? 0 : r.GetInt32(2),
            CountRegleur      = r.IsDBNull(3) ? 0 : r.GetInt32(3),
            AbsentCount       = r.IsDBNull(4) ? 0 : r.GetInt32(4),
            WithPointage      = r.IsDBNull(5) ? 0 : r.GetInt32(5),
            RetardCount       = r.IsDBNull(6) ? 0 : r.GetInt32(6),
            AvgRetardMetier   = r.IsDBNull(7) ? 0 : Math.Round(Convert.ToDouble(r[7]), 1),
            TauxAbsence       = r.IsDBNull(8) ? 0 : Math.Round(Convert.ToDouble(r[8]), 1),
            AvgPresenceReelle = r.IsDBNull(9) ? 0 : Math.Round(Convert.ToDouble(r[9]), 2),
            // nouvelles stats production
            AvgTrs            = r.IsDBNull(10) ? 0 : Math.Round(Convert.ToDouble(r[10]), 1),
            TotalQuantiteRebut = r.IsDBNull(11) ? 0 : Math.Round(Convert.ToDouble(r[11]), 0),
            AvgTauxRebut      = r.IsDBNull(12) ? 0 : Math.Round(Convert.ToDouble(r[12]), 2),
            AvgPerformance    = r.IsDBNull(13) ? 0 : Math.Round(Convert.ToDouble(r[13]), 1),
            TotalPannes       = r.IsDBNull(14) ? 0 : Math.Round(Convert.ToDouble(r[14]), 0),
        };
    }

    // ─────────────────────────────────────────────────────────────────────
    //  Lecture complète (analytics)
    // ─────────────────────────────────────────────────────────────────────
    public async Task<List<MergedRow>> ReadAllAsync(MergedDataFilterDto filters)
    {
        var (where, parms) = BuildWhere(filters);

        string sql = $@"
            SELECT CONVERT(VARCHAR(10), Date, 23) AS Date,
                   Matricule, Fonction, Production, Equipe, Secteur_Source, UAP,
                   Nom, Prenom, DEPT, Activite,
                   Presence_Reelle, OvertimeHours, Retard_Brut_Min, Retard_Metier_Min,
                   CAST(Is_Absent AS INT) AS Is_Absent,
                   Abs_Non_Justifiee, Duree_Abs_Non_Justifiee,
                   Entree_1, Sortie_1, Entree_2, Sortie_2,
                   Tfonct, Tppan, NbPannes, NbOperateur, COALESCE(Objectif, ObjectifPdc) AS Objectif, ObjectifPdc,
                   Cadence, Projet, Superviseur, TRS, QuantiteRebut, TauxRebut, Chafab,
                   Activite_Code, source_id
            FROM MergedDataSnapshot WHERE {where} ORDER BY Date ASC";

        var result = new List<MergedRow>();
        using var conn = new SqlConnection(_conn);
        await conn.OpenAsync();
        using var cmd = new SqlCommand(sql, conn) { CommandTimeout = 120 };
        foreach (var p in parms) cmd.Parameters.Add(Clone(p));
        using var reader = await cmd.ExecuteReaderAsync();

        while (await reader.ReadAsync())
        {
            var dto = MapRow(reader);
            result.Add(new MergedRow
            {
                Date                 = dto.Date,
                Matricule            = dto.Matricule,
                Fonction             = dto.Fonction,
                Production           = dto.Production,
                Equipe               = dto.Equipe,
                SecteurSource        = dto.SecteurSource,
                UAP                  = dto.UAP,
                Nom                  = dto.Nom,
                Prenom               = dto.Prenom,
                DEPT                 = dto.DEPT,
                Activite             = dto.Activite,
                PresenceReelle       = dto.PresenceReelle,
                OvertimeHours        = dto.OvertimeHours,
                RetardBrutMin        = dto.RetardBrutMin,
                RetardMetierMin      = dto.RetardMetierMin,
                IsAbsent             = dto.IsAbsent.HasValue ? dto.IsAbsent.Value == 1 : null,
                AbsNonJustifiee      = dto.AbsNonJustifiee,
                DureeAbsNonJustifiee = dto.DureeAbsNonJustifiee,
                Entree1              = dto.Entree1,
                Sortie1              = dto.Sortie1,
                Entree2              = dto.Entree2,
                Sortie2              = dto.Sortie2,
                // ── nouvelles colonnes ────────────────────────
                Tfonct        = dto.Tfonct,
                Tppan         = dto.Tppan,
                NbPannes      = dto.NbPannes,
                NbOperateur   = dto.NbOperateur,
                Objectif      = dto.Objectif,
                ObjectifPdc   = dto.ObjectifPdc,
                Cadence       = dto.Cadence,
                Projet        = dto.Projet,
                Superviseur   = dto.Superviseur,
                Trs           = dto.Trs,
                QuantiteRebut = dto.QuantiteRebut,
                TauxRebut     = dto.TauxRebut,
                Chafab        = dto.Chafab,
            });
        }

        return result;
    }

    // ─────────────────────────────────────────────────────────────────────
    //  Helpers privés
    // ─────────────────────────────────────────────────────────────────────
    private static (string Where, List<SqlParameter> Params) BuildWhere(MergedDataFilterDto f)
    {
        var clauses = new List<string> { "1=1" };
        var parms   = new List<SqlParameter>();

        if (!string.IsNullOrWhiteSpace(f.StartDate))
        {
            clauses.Add("Date >= @startDate");
            parms.Add(new SqlParameter("@startDate", SqlDbType.Date) { Value = DateTime.Parse(f.StartDate) });
        }
        if (!string.IsNullOrWhiteSpace(f.EndDate))
        {
            clauses.Add("Date <= @endDate");
            parms.Add(new SqlParameter("@endDate", SqlDbType.Date) { Value = DateTime.Parse(f.EndDate) });
        }
        if (!string.IsNullOrWhiteSpace(f.Equipe))
        {
            clauses.Add("Equipe = @equipe");
            parms.Add(new SqlParameter("@equipe", SqlDbType.NVarChar, 50) { Value = f.Equipe });
        }
        if (!string.IsNullOrWhiteSpace(f.Fonction) &&
            new[] { "OPERATEUR", "REGLEUR" }.Contains(f.Fonction.ToUpper()))
        {
            clauses.Add("Fonction = @fonction");
            parms.Add(new SqlParameter("@fonction", SqlDbType.NVarChar, 50) { Value = f.Fonction.ToUpper() });
        }
        if (!string.IsNullOrWhiteSpace(f.Uap))
        {
            clauses.Add("UAP = @uap");
            parms.Add(new SqlParameter("@uap", SqlDbType.NVarChar, 50) { Value = f.Uap });
        }
        if (!string.IsNullOrWhiteSpace(f.Secteur))
        {
            clauses.Add("Secteur_Source = @secteur");
            parms.Add(new SqlParameter("@secteur", SqlDbType.NVarChar, 100) { Value = f.Secteur });
        }
        if (!string.IsNullOrWhiteSpace(f.Superviseur))
        {
            clauses.Add("Superviseur = @superviseur");
            parms.Add(new SqlParameter("@superviseur", SqlDbType.NVarChar, 255) { Value = f.Superviseur });
        }
        if (!string.IsNullOrWhiteSpace(f.Activite))
        {
            // Filtre par activité via sous-requête DIM_SECTEUR — source de vérité fiable
            // Secteur_Source est toujours peuplé, évite les problèmes de snapshot obsolète
            clauses.Add("Secteur_Source IN (SELECT Secteur_Code FROM DIM_SECTEUR WHERE Activite_Code = @activite)");
            parms.Add(new SqlParameter("@activite", SqlDbType.NVarChar, 10) { Value = f.Activite.Trim().ToUpper() });
        }
        if (!string.IsNullOrWhiteSpace(f.Search))
        {
            clauses.Add("(Matricule LIKE @search OR DEPT LIKE @search)");
            parms.Add(new SqlParameter("@search", SqlDbType.NVarChar, 100) { Value = $"%{f.Search.Trim()}%" });
        }

        return (string.Join(" AND ", clauses), parms);
    }

    private static MergedDataRowDto MapRow(SqlDataReader r) => new()
    {
        Date                 = r.IsDBNull(0)  ? null : r.GetString(0),
        Matricule            = r.IsDBNull(1)  ? null : r.GetString(1),
        Fonction             = r.IsDBNull(2)  ? null : r.GetString(2),
        Production           = r.IsDBNull(3)  ? null : Convert.ToDouble(r[3]),
        Equipe               = r.IsDBNull(4)  ? null : r.GetString(4),
        SecteurSource        = r.IsDBNull(5)  ? null : r.GetString(5),
        UAP                  = r.IsDBNull(6)  ? null : r.GetString(6),
        Nom                  = r.IsDBNull(7)  ? null : r.GetString(7),
        Prenom               = r.IsDBNull(8)  ? null : r.GetString(8),
        DEPT                 = r.IsDBNull(9)  ? null : r.GetString(9),
        Activite             = r.IsDBNull(10) ? null : r.GetString(10),
        PresenceReelle       = r.IsDBNull(11) ? null : Convert.ToDouble(r[11]),
        OvertimeHours        = r.IsDBNull(12) ? null : Convert.ToDouble(r[12]),
        RetardBrutMin        = r.IsDBNull(13) ? null : Convert.ToDouble(r[13]),
        RetardMetierMin      = r.IsDBNull(14) ? null : Convert.ToDouble(r[14]),
        IsAbsent             = r.IsDBNull(15) ? null : Convert.ToInt32(r[15]),
        AbsNonJustifiee      = r.IsDBNull(16) ? null : Convert.ToDouble(r[16]),
        DureeAbsNonJustifiee = r.IsDBNull(17) ? null : Convert.ToDouble(r[17]),
        Entree1              = r.IsDBNull(18) ? null : Convert.ToDouble(r[18]),
        Sortie1              = r.IsDBNull(19) ? null : Convert.ToDouble(r[19]),
        Entree2              = r.IsDBNull(20) ? null : Convert.ToDouble(r[20]),
        Sortie2              = r.IsDBNull(21) ? null : Convert.ToDouble(r[21]),
        // ── nouvelles colonnes (ordinals 22–34) ─────────────────
        Tfonct        = r.IsDBNull(22) ? null : Convert.ToDouble(r[22]),
        Tppan         = r.IsDBNull(23) ? null : Convert.ToDouble(r[23]),
        NbPannes      = r.IsDBNull(24) ? null : Convert.ToDouble(r[24]),
        NbOperateur   = r.IsDBNull(25) ? null : Convert.ToDouble(r[25]),
        Objectif      = r.IsDBNull(26) ? null : Convert.ToDouble(r[26]),
        ObjectifPdc   = r.IsDBNull(27) ? null : Convert.ToDouble(r[27]),
        Cadence       = r.IsDBNull(28) ? null : Convert.ToDouble(r[28]),
        Projet        = r.IsDBNull(29) ? null : r.GetString(29),
        Superviseur   = r.IsDBNull(30) ? null : r.GetString(30),
        Trs           = r.IsDBNull(31) ? null : Convert.ToDouble(r[31]),
        QuantiteRebut = r.IsDBNull(32) ? null : Convert.ToDouble(r[32]),
        TauxRebut     = r.IsDBNull(33) ? null : Convert.ToDouble(r[33]),
        Chafab        = r.IsDBNull(34) ? null : Convert.ToDouble(r[34]),
        ActiviteCode  = r.IsDBNull(35) ? null : r.GetString(35),
        SourceId      = r.IsDBNull(36) ? null : r.GetInt32(36),
    };

    private static DataTable BuildDataTable(List<MergedRow> rows)
    {
        var dt = new DataTable();
        dt.Columns.Add("Date",                    typeof(object));
        dt.Columns.Add("Matricule",               typeof(string));
        dt.Columns.Add("Fonction",                typeof(string));
        dt.Columns.Add("Production",              typeof(double));
        dt.Columns.Add("Equipe",                  typeof(string));
        dt.Columns.Add("Secteur_Source",          typeof(string));
        dt.Columns.Add("UAP",                     typeof(string));
        dt.Columns.Add("Nom",                     typeof(string));
        dt.Columns.Add("Prenom",                  typeof(string));
        dt.Columns.Add("DEPT",                    typeof(string));
        dt.Columns.Add("Activite",                typeof(string));
        dt.Columns.Add("Presence_Reelle",         typeof(double));
        dt.Columns.Add("OvertimeHours",           typeof(double));
        dt.Columns.Add("Retard_Brut_Min",         typeof(double));
        dt.Columns.Add("Retard_Metier_Min",       typeof(double));
        dt.Columns.Add("Is_Absent",               typeof(bool));
        dt.Columns.Add("Abs_Non_Justifiee",       typeof(double));
        dt.Columns.Add("Duree_Abs_Non_Justifiee", typeof(double));
        dt.Columns.Add("Entree_1",                typeof(double));
        dt.Columns.Add("Sortie_1",                typeof(double));
        dt.Columns.Add("Entree_2",                typeof(double));
        dt.Columns.Add("Sortie_2",                typeof(double));
        // ── nouvelles colonnes ──────────────────────────────────────
        dt.Columns.Add("Tfonct",        typeof(double));
        dt.Columns.Add("Tppan",         typeof(double));
        dt.Columns.Add("NbPannes",      typeof(double));
        dt.Columns.Add("NbOperateur",   typeof(double));
        dt.Columns.Add("Objectif",      typeof(double));
        dt.Columns.Add("ObjectifPdc",   typeof(double));
        dt.Columns.Add("Cadence",       typeof(double));
        dt.Columns.Add("Projet",        typeof(string));
        dt.Columns.Add("Superviseur",   typeof(string));
        dt.Columns.Add("TRS",           typeof(double));
        dt.Columns.Add("QuantiteRebut", typeof(double));
        dt.Columns.Add("TauxRebut",     typeof(double));
        dt.Columns.Add("Chafab",        typeof(double));
        dt.Columns.Add("Activite_Code", typeof(string));
        dt.Columns.Add("source_id",     typeof(int));

        static object V(object? v) => v ?? DBNull.Value;

        foreach (var row in rows)
        {
            DateTime? d = null;
            if (!string.IsNullOrEmpty(row.Date) && DateTime.TryParse(row.Date, out var parsed)) d = parsed;

            dt.Rows.Add(
                d.HasValue ? (object)d.Value : DBNull.Value,
                V(row.Matricule), V(row.Fonction), V(row.Production),
                V(row.Equipe), V(row.SecteurSource), V(row.UAP),
                V(row.Nom), V(row.Prenom), V(row.DEPT), V(row.Activite),
                V(row.PresenceReelle), V(row.OvertimeHours),
                V(row.RetardBrutMin), V(row.RetardMetierMin),
                row.IsAbsent.HasValue ? (object)row.IsAbsent.Value : DBNull.Value,
                V(row.AbsNonJustifiee), V(row.DureeAbsNonJustifiee),
                V(row.Entree1), V(row.Sortie1), V(row.Entree2), V(row.Sortie2),
                // nouvelles colonnes
                V(row.Tfonct), V(row.Tppan), V(row.NbPannes), V(row.NbOperateur),
                V(row.Objectif), V(row.ObjectifPdc), V(row.Cadence),
                V(row.Projet), V(row.Superviseur),
                V(row.Trs), V(row.QuantiteRebut), V(row.TauxRebut), V(row.Chafab),
                V(row.ActiviteCode),
                row.SourceId.HasValue ? (object)row.SourceId.Value : DBNull.Value
            );
        }

        return dt;
    }

    private static void MapColumns(SqlBulkCopy bulk)
    {
        string[] cols = {
            "Date", "Matricule", "Fonction", "Production", "Equipe",
            "Secteur_Source", "UAP", "Nom", "Prenom", "DEPT", "Activite",
            "Presence_Reelle", "OvertimeHours", "Retard_Brut_Min", "Retard_Metier_Min",
            "Is_Absent", "Abs_Non_Justifiee", "Duree_Abs_Non_Justifiee",
            "Entree_1", "Sortie_1", "Entree_2", "Sortie_2",
            // nouvelles colonnes
            "Tfonct", "Tppan", "NbPannes", "NbOperateur", "Objectif", "ObjectifPdc",
            "Cadence", "Projet", "Superviseur", "TRS", "QuantiteRebut", "TauxRebut", "Chafab",
            "Activite_Code", "source_id"
        };
        foreach (var c in cols) bulk.ColumnMappings.Add(c, c);
    }

    private static async Task ExecAsync(SqlConnection conn, string sql)
    {
        using var cmd = new SqlCommand(sql, conn) { CommandTimeout = 60 };
        await cmd.ExecuteNonQueryAsync();
    }

    /// <summary>Clone un SqlParameter pour pouvoir le réutiliser dans deux commandes.</summary>
    private static SqlParameter Clone(SqlParameter p) =>
        new(p.ParameterName, p.SqlDbType, p.Size) { Value = p.Value };
}
