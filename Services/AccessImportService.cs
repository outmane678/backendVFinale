using System.Data;
using System.Data.OleDb;
using System.Globalization;
using System.Runtime.Versioning;
using System.Text.RegularExpressions;
using Microsoft.Data.SqlClient;

namespace backendVFinale.Services;

public class ImportState
{
    public bool Running { get; set; }
    public string Status { get; set; } = "idle";
    public string? CurrentSector { get; set; }
    public string? CurrentTable { get; set; }
    public int SectorsTotal { get; set; }
    public int SectorsDone { get; set; }
    public int TotalRows { get; set; }
    public string? LastError { get; set; }
    public DateTime? StartedAt { get; set; }
    public DateTime? FinishedAt { get; set; }
}

[SupportedOSPlatform("windows")]
public class AccessImportService
{
    private readonly IConfiguration _config;
    private readonly ILogger<AccessImportService> _logger;
    private readonly ImportState _state = new();
    private static readonly object _lock = new();

    // Pattern dynamique : DATA_SECTEUR_{TYPE}{NN}_{CODE}_{ANNEE}_V{X}
    // TYPE = ASS | EMB (ou tout autre préfixe à 3 lettres)
    // NN   = numéro 2 chiffres (00 = calendrier COMUN, 01+ = secteur)
    // CODE = code secteur (ex: PLT, PSE, MAN, AUTO, COMUN...)
    private static readonly Regex SectorFilePattern = new(
        @"^DATA_SECTEUR_(?<type>[A-Z]{3})(?<num>\d{2})_(?<code>[A-Z0-9]+)_\d{4}_V\d+$",
        RegexOptions.IgnoreCase | RegexOptions.Compiled);

    /// <summary>
    /// Parse un nom de fichier Access et retourne (type, numéro, code) ou null si non reconnu.
    /// Ex: "DATA_SECTEUR_ASS01_PLT_2026_V0" → ("ASS", "01", "PLT")
    /// Ex: "DATA_SECTEUR_EMB00_COMUN_2026_V0" → ("EMB", "00", "COMUN")
    /// </summary>
    private static (string type, string num, string code)? ParseSectorFile(string baseName)
    {
        var match = SectorFilePattern.Match(baseName);
        if (!match.Success) return null;
        return (match.Groups["type"].Value.ToUpper(),
                match.Groups["num"].Value,
                match.Groups["code"].Value.ToUpper());
    }

    public AccessImportService(IConfiguration config, ILogger<AccessImportService> logger)
    {
        _config = config;
        _logger = logger;
    }

    public ImportState GetState()
    {
        lock (_lock) return _state;
    }

    private string GetConnStr()
    {
        var useTest = _config.GetValue<bool>("ImportScheduler:UseTestDb");
        return useTest
            ? _config.GetConnectionString("GmdTest")!
            : _config.GetConnectionString("GmdProject")!;
    }

    // ── Démarrage de l'import ─────────────────────────────────────────────

    /// <summary>
    /// Import depuis une liste de chemins de fichiers Access (provenant de la table Sources).
    /// Chaque path doit pointer vers un .accdb existant dont le nom respecte le pattern secteur.
    /// </summary>
    public (string message, List<string> sectors) StartImportFromFiles(List<(int sourceId, string path, string? secteurCode, string? activiteCode)> sourceFiles, string? sectorFilter = null)
    {
        lock (_lock)
        {
            if (_state.Running)
                throw new InvalidOperationException("Un import est deja en cours.");
        }

        if (sourceFiles.Count == 0)
            throw new ArgumentException("Aucun chemin de fichier fourni.");

        var normalizedFilter = string.IsNullOrWhiteSpace(sectorFilter) || sectorFilter.Equals("null", StringComparison.OrdinalIgnoreCase)
            ? null
            : sectorFilter.Trim().ToUpper();

        var sectorsToProcess = new List<(string filePath, string code, string activiteCode, int sourceId)>();
        var errors = new List<string>();

        foreach (var (sourceId, rawPath, secteurCodeOverride, activiteCodeOverride) in sourceFiles)
        {
            var fullPath = NormalizeAccessPath(rawPath);

            if (!File.Exists(fullPath))
            {
                errors.Add($"Fichier introuvable : {fullPath}");
                _logger.LogWarning("Source ignoree — fichier introuvable : {Path}", fullPath);
                continue;
            }

            string code, type;

            if (!string.IsNullOrWhiteSpace(secteurCodeOverride) && !string.IsNullOrWhiteSpace(activiteCodeOverride))
            {
                // Priorité aux champs explicites (renseignés manuellement dans la source)
                code = secteurCodeOverride.Trim().ToUpper();
                type = activiteCodeOverride.Trim().ToUpper();
            }
            else
            {
                // Fallback : parser le nom du fichier
                var baseName = Path.GetFileNameWithoutExtension(fullPath);
                var parsed = ParseSectorFile(baseName);
                if (parsed is null)
                {
                    errors.Add($"Nom de fichier non reconnu : {baseName}");
                    _logger.LogWarning("Source ignoree — pattern non reconnu : {Name}", baseName);
                    continue;
                }
                var (parsedType, num, parsedCode) = parsed.Value;
                if (num == "00") continue; // calendrier
                code = parsedCode;
                type = parsedType;
            }

            if (normalizedFilter is null || code.Equals(normalizedFilter, StringComparison.OrdinalIgnoreCase))
                sectorsToProcess.Add((fullPath, code, type, sourceId));
        }

        if (sectorsToProcess.Count == 0)
            throw new ArgumentException(errors.Count > 0
                ? $"Aucun fichier valide. Erreurs: {string.Join("; ", errors)}"
                : "Aucun fichier Access reconnu parmi les sources.");

        _logger.LogInformation("Import depuis Sources — secteurs detectes: {Sectors}",
            string.Join(", ", sectorsToProcess.Select(s => s.code)));

        LaunchImport(sectorsToProcess);

        return ("Import demarre depuis Sources", sectorsToProcess.Select(s => s.code).ToList());
    }

    /// <summary>
    /// Import depuis un dossier (mode legacy / fallback).
    /// </summary>
    public (string message, List<string> sectors) StartImport(string folder, string? sectorFilter = null)
    {
        lock (_lock)
        {
            if (_state.Running)
                throw new InvalidOperationException("Un import est deja en cours.");
        }

        if (!Directory.Exists(folder))
            throw new ArgumentException($"Dossier introuvable : {folder}");

        var allFiles = Directory.GetFiles(folder, "*.accdb");
        if (allFiles.Length == 0)
            throw new ArgumentException("Aucun fichier .accdb dans ce dossier.");

        var normalizedFilter = string.IsNullOrWhiteSpace(sectorFilter) || sectorFilter.Equals("null", StringComparison.OrdinalIgnoreCase)
            ? null
            : sectorFilter.Trim().ToUpper();

        var sectorsToProcess = new List<(string filePath, string code, string activiteCode, int sourceId)>();

        foreach (var file in allFiles)
        {
            var baseName = Path.GetFileNameWithoutExtension(file);
            var parsed = ParseSectorFile(baseName);
            if (parsed is null) continue;

            var (type, num, code) = parsed.Value;
            if (num == "00") continue;

            if (normalizedFilter is null || code.Equals(normalizedFilter, StringComparison.OrdinalIgnoreCase))
                sectorsToProcess.Add((file, code, type, 0)); // sourceId=0 pour import legacy dossier
        }

        if (sectorsToProcess.Count == 0)
            throw new ArgumentException(normalizedFilter is null
                ? "Aucun fichier Access reconnu dans ce dossier."
                : $"Aucun fichier Access pour le secteur '{normalizedFilter}'.");

        _logger.LogInformation("Secteurs detectes dynamiquement: {Sectors}",
            string.Join(", ", sectorsToProcess.Select(s => s.code)));

        LaunchImport(sectorsToProcess);

        return ("Import demarre", sectorsToProcess.Select(s => s.code).ToList());
    }

    /// <summary>
    /// Normalise un path Source : supprime les guillemets englobants, ajoute .accdb si absent.
    /// </summary>
    private static string NormalizeAccessPath(string path)
    {
        var trimmed = path.Trim().Trim('"').Trim();
        if (!trimmed.EndsWith(".accdb", StringComparison.OrdinalIgnoreCase))
            trimmed += ".accdb";
        return trimmed;
    }

    private void LaunchImport(List<(string filePath, string code, string activiteCode, int sourceId)> sectorsToProcess)
    {
        lock (_lock)
        {
            _state.Running    = true;
            _state.Status     = "running";
            _state.StartedAt  = DateTime.UtcNow;
            _state.FinishedAt = null;
            _state.SectorsTotal = sectorsToProcess.Count;
            _state.SectorsDone  = 0;
            _state.TotalRows    = 0;
            _state.LastError    = null;
        }

        _ = Task.Run(() => RunAllAsync(sectorsToProcess));
    }

    // ── Boucle principale ─────────────────────────────────────────────────

    private async Task RunAllAsync(List<(string filePath, string code, string activiteCode, int sourceId)> sectors)
    {
        var connStr = GetConnStr();
        _logger.LogInformation("Import vers: {Db}", connStr.Contains("TEST") ? "GMD_PROJECT_TEST" : "GMD_PROJECT");

        try
        {
            // ETAPE 0 : S'assurer que source_id existe dans toutes les tables AVANT tout insert
            await EnsureSourceColumns(connStr);

            // ETAPE 0.1 : Calendrier (fichiers COMUN détectés dynamiquement)
            lock (_lock) { _state.CurrentSector = "CALENDRIER"; _state.CurrentTable = "DIM_CALENDRIER"; }
            var folder = Path.GetDirectoryName(sectors.First().filePath)!;
            await ImportCalendrier(connStr, folder, sectors.First().sourceId);

            // ETAPE 0.5 : Auto-enregistrer les secteurs dans DIM_SECTEUR (avec Activite_Code correct)
            await EnsureSectorsExist(connStr, sectors.Select(s => (s.code, s.activiteCode, s.sourceId)).Distinct().ToList());

            foreach (var (filePath, code, _, sourceId) in sectors)
            {
                lock (_lock) { _state.CurrentSector = code; }
                _logger.LogInformation("Secteur {Code} → {File}", code, Path.GetFileName(filePath));

                await ProcessSectorAsync(connStr, filePath, code, sourceId);

                lock (_lock) { _state.SectorsDone++; }
            }

            lock (_lock) { _state.Status = "done"; }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Import fatal");
            lock (_lock) { _state.Status = "error"; _state.LastError = ex.Message; }
        }
        finally
        {
            lock (_lock)
            {
                _state.Running    = false;
                _state.FinishedAt = DateTime.UtcNow;
                _state.CurrentSector = null;
                _state.CurrentTable  = null;
            }
        }
    }

    // ── Traitement d'un secteur ───────────────────────────────────────────

    private async Task ProcessSectorAsync(string connStr, string accessFile, string sector, int sourceId)
    {
        var oleConnStr = $"Provider=Microsoft.ACE.OLEDB.12.0;Data Source={accessFile};";

        using var sql = new SqlConnection(connStr);
        await sql.OpenAsync();

        // ETAPE 1 : Dimensions (petites tables, insertion directe)
        lock (_lock) { _state.CurrentTable = "DIM_PDC"; }
        await ImportPdc(sql, oleConnStr, sector, sourceId);

        lock (_lock) { _state.CurrentTable = "DIM_SUPERVISEUR"; }
        await ImportSuperviseur(sql, oleConnStr, sector, sourceId);

        lock (_lock) { _state.CurrentTable = "DIM_GAMME"; }
        await ImportGamme(sql, oleConnStr, sector, sourceId);

        // ETAPE 2 : Charger les FK en mémoire pour résolution rapide
        var pdcMap  = await LoadLookup(sql, $"SELECT PDC_PROD, PDC_ID FROM DIM_PDC WHERE Secteur_Code='{sector}'");
        var gammeMap = await LoadLookup(sql, $"SELECT ID_GAMME, Gamme_ID FROM DIM_GAMME WHERE Secteur_Code='{sector}'");
        var supMap  = await LoadLookup(sql, $"SELECT Nom_Prenom, Superviseur_ID FROM DIM_SUPERVISEUR WHERE Secteur_Code='{sector}'");

        // ETAPE 3 : FACT_FABRICATION (bulk avec FKs résolues en mémoire)
        lock (_lock) { _state.CurrentTable = "FACT_FABRICATION"; }
        var fabMap = await ImportFabrication(sql, oleConnStr, sector, pdcMap, gammeMap, supMap, sourceId);

        // ETAPE 4 : FACT_FAB_REFERENCE (unpivot Ref1..Ref5 / Qte1..Qte5)
        lock (_lock) { _state.CurrentTable = "FACT_FAB_REFERENCE"; }
        await ImportReference(sql, oleConnStr, sector, fabMap);

        // ETAPE 5 : FACT_FAB_REBUT (unpivot RE_IN_1..5, RE_EX_1..5)
        lock (_lock) { _state.CurrentTable = "FACT_FAB_REBUT"; }
        await ImportRebut(sql, oleConnStr, sector, fabMap);

        // ETAPE 6 : FACT_FAB_MOD (bulk avec FK Fabrication_ID)
        lock (_lock) { _state.CurrentTable = "FACT_FAB_MOD"; }
        await ImportMod(sql, oleConnStr, sector, fabMap);
    }

    // ── DIM_PDC ───────────────────────────────────────────────────────────

    private async Task ImportPdc(SqlConnection sql, string oleConnStr, string sector, int sourceId)
    {
        var dt = ReadAccessTable(oleConnStr, "T00_PDC");
        if (dt is null) return;

        var colPdc = FirstCol(dt, "PDC_Fab", "PDC_PROD");
        if (colPdc is null) return;

        int n = 0;
        foreach (DataRow row in dt.Rows)
        {
            var pdcProd = row[colPdc]?.ToString()?.Trim();
            if (string.IsNullOrEmpty(pdcProd)) continue;

            var cmd = sql.CreateCommand();
            cmd.CommandText = $"""
                IF NOT EXISTS (SELECT 1 FROM DIM_PDC WHERE Secteur_Code=@s AND PDC_PROD=@p)
                INSERT INTO DIM_PDC (source_id,Secteur_Code,PDC_PROD,PDC_SAP,Chafab,UAP,Zap,Designation,Qte,Taux,Objectif)
                VALUES (@sid,@s,@p,@ps,@cf,@uap,@zap,@des,@qte,@taux,@obj)
            """;
            cmd.Parameters.AddWithValue("@sid", sourceId > 0 ? sourceId : DBNull.Value);
            cmd.Parameters.AddWithValue("@s",   sector);
            cmd.Parameters.AddWithValue("@p",   pdcProd);
            cmd.Parameters.AddWithValue("@ps",  TryGet(row, "PDC_SAP"));
            cmd.Parameters.AddWithValue("@cf",  TryGetFloat(row, "Chafab"));
            cmd.Parameters.AddWithValue("@uap", TryGet(row, "UAP"));
            cmd.Parameters.AddWithValue("@zap", TryGet(row, "ZAP"));
            cmd.Parameters.AddWithValue("@des", TryGet(row, "Designation"));
            cmd.Parameters.AddWithValue("@qte", TryGetFloat(row, "Qte"));
            cmd.Parameters.AddWithValue("@taux",TryGetFloat(row, "Taux"));
            cmd.Parameters.AddWithValue("@obj", TryGetFloat(row, "Objectif"));
            await cmd.ExecuteNonQueryAsync();
            n++;
        }
        AddRows(n);
        _logger.LogInformation("  DIM_PDC {Sector}: {N} lignes", sector, n);
    }

    // ── DIM_SUPERVISEUR ───────────────────────────────────────────────────

    private async Task ImportSuperviseur(SqlConnection sql, string oleConnStr, string sector, int sourceId)
    {
        var dt = ReadAccessTable(oleConnStr, "T00_SUPERVISEUR");
        if (dt is null)
        {
            _logger.LogWarning("  DIM_SUPERVISEUR {Sector}: table T00_SUPERVISEUR introuvable", sector);
            return;
        }

        _logger.LogInformation("  DIM_SUPERVISEUR {Sector}: colonnes = [{Cols}]", sector,
            string.Join(", ", dt.Columns.Cast<DataColumn>().Select(c => c.ColumnName)));

        var colNom = FirstCol(dt, "Nom prenom", "Nom_Prenom", "Nom Prenom", "NOM_PRENOM", "NOM PRENOM", "Superviseur", "Nom", "superviseur");
        if (colNom is null)
        {
            _logger.LogWarning("  DIM_SUPERVISEUR {Sector}: colonne Nom introuvable", sector);
            return;
        }

        int n = 0;
        _logger.LogInformation("  DIM_SUPERVISEUR {Sector}: {Rows} lignes Access, colNom={Col}", sector, dt.Rows.Count, colNom);
        foreach (DataRow row in dt.Rows)
        {
            var nom = row[colNom]?.ToString()?.Trim();
            if (string.IsNullOrEmpty(nom)) { _logger.LogWarning("  DIM_SUPERVISEUR {Sector}: nom vide ignore", sector); continue; }

            try
            {
                var cmd = sql.CreateCommand();
                cmd.CommandText = $"""
                    IF NOT EXISTS (SELECT 1 FROM DIM_SUPERVISEUR WHERE Secteur_Code=@s AND Nom_Prenom=@n)
                    INSERT INTO DIM_SUPERVISEUR (source_id,Secteur_Code,Nom_Prenom,UAP)
                    VALUES (@sid,@s,@n,@uap)
                """;
                cmd.Parameters.AddWithValue("@sid", sourceId > 0 ? sourceId : DBNull.Value);
                cmd.Parameters.AddWithValue("@s",   sector);
                cmd.Parameters.AddWithValue("@n",   nom);
                cmd.Parameters.AddWithValue("@uap", TryGet(row, "UAP"));
                await cmd.ExecuteNonQueryAsync();
                n++;
            }
            catch (Exception ex)
            {
                _logger.LogError("  DIM_SUPERVISEUR {Sector}: erreur INSERT '{Nom}': {Err}", sector, nom, ex.Message);
            }
        }
        AddRows(n);
        _logger.LogInformation("  DIM_SUPERVISEUR {Sector}: {N} lignes inserees", sector, n);
    }

    // ── DIM_GAMME ─────────────────────────────────────────────────────────

    private async Task ImportGamme(SqlConnection sql, string oleConnStr, string sector, int sourceId)
    {
        var dt = ReadAccessTable(oleConnStr, "IMPORT_GAMME");
        if (dt is null) return;

        var colId = FirstCol(dt, "ID_GAMME", "Lien_Gamme");
        if (colId is null) return;

        int n = 0;
        foreach (DataRow row in dt.Rows)
        {
            var idGamme = row[colId]?.ToString()?.Trim();
            if (string.IsNullOrEmpty(idGamme)) continue;

            var cmd = sql.CreateCommand();
            cmd.CommandText = $"""
                IF NOT EXISTS (SELECT 1 FROM DIM_GAMME WHERE Secteur_Code=@s AND ID_GAMME=@g)
                INSERT INTO DIM_GAMME (source_id,Secteur_Code,ID_GAMME,PROJET,ARTICLE_INTRA1,OP,CATEGORIE,UAP,ZAP,CADENCE,PRX_STAND)
                VALUES (@sid,@s,@g,@prj,@art,@op,@cat,@uap,@zap,@cad,@prx)
            """;
            cmd.Parameters.AddWithValue("@sid", sourceId > 0 ? sourceId : DBNull.Value);
            cmd.Parameters.AddWithValue("@s",   sector);
            cmd.Parameters.AddWithValue("@g",   idGamme);
            cmd.Parameters.AddWithValue("@prj", TryGet(row, "PROJET"));
            cmd.Parameters.AddWithValue("@art", TryGet(row, "ARTICLE_INTRA1"));
            cmd.Parameters.AddWithValue("@op",  TryGet(row, "OP"));
            cmd.Parameters.AddWithValue("@cat", TryGet(row, "CATEGORIE"));
            cmd.Parameters.AddWithValue("@uap", TryGet(row, "UAP"));
            cmd.Parameters.AddWithValue("@zap", TryGet(row, "ZAP"));
            cmd.Parameters.AddWithValue("@cad", TryGetFloat(row, "CADENCE"));
            cmd.Parameters.AddWithValue("@prx", TryGetFloat(row, "PRX_STAND"));
            await cmd.ExecuteNonQueryAsync();
            n++;
        }
        AddRows(n);
        _logger.LogInformation("  DIM_GAMME {Sector}: {N} lignes", sector, n);
    }

    // ── FACT_FABRICATION ──────────────────────────────────────────────────

    private async Task<Dictionary<int, int>> ImportFabrication(
        SqlConnection sql, string oleConnStr, string sector,
        Dictionary<string, int> pdcMap,
        Dictionary<string, int> gammeMap,
        Dictionary<string, int> supMap,
        int sourceId)
    {
        var dt = ReadAccessTable(oleConnStr, "T01_FAB");
        var fabMap = new Dictionary<int, int>(); // idOfSource → Fabrication_ID
        if (dt is null) return fabMap;

        var table = new DataTable();
        table.Columns.Add("source_id",     typeof(int));
        table.Columns.Add("Secteur_Code",   typeof(string));
        table.Columns.Add("ID_OF_Source",   typeof(int));
        table.Columns.Add("Date_Cpt",       typeof(DateTime));
        table.Columns.Add("Num_OF",         typeof(string));
        table.Columns.Add("Periode",        typeof(string));
        table.Columns.Add("Equipe",         typeof(string));
        table.Columns.Add("PDC_ID",         typeof(int));
        table.Columns.Add("Gamme_ID",       typeof(int));
        table.Columns.Add("Superviseur_ID", typeof(int));
        table.Columns.Add("NB_Regleur",     typeof(double));
        table.Columns.Add("NB_Operateur",   typeof(double));
        table.Columns.Add("Chafab",         typeof(double));
        foreach (var col in new[] { "TFONCT","TDNET","TDREU","TDPAU","TDSCH","TDMET",
            "TDMAP","TDMAI","TIENE","TIPER","TIQUA","TIMAT","TIMET","TIBOB",
            "NBCHGBOB","TPCHG","TPREG","TPOUT","TPONC","TPPAN","GRPAN","TAQRQC" })
            table.Columns.Add(col, typeof(double));
        table.Columns.Add("NB_Pannes",  typeof(double));
        table.Columns.Add("Etat_Outil", typeof(string));
        table.Columns.Add("UAP",        typeof(string));
        table.Columns.Add("ZAP",        typeof(string));

        foreach (DataRow row in dt.Rows)
        {
            if (!int.TryParse(row["ID_OF"]?.ToString(), out var idOf)) continue;
            if (!DateTime.TryParse(row["Date_Cpt"]?.ToString(), out var dateCpt)) continue;

            var pdcProd  = TryGet(row, "PDC_Fab");
            var lienGamme = TryGet(row, "Lien_Gamme").ToString();
            var sup      = TryGet(row, "Superviseur").ToString();

            pdcMap.TryGetValue(pdcProd.ToString() ?? "", out var pdcId);
            gammeMap.TryGetValue(lienGamme ?? "", out var gammeId);
            supMap.TryGetValue(sup ?? "", out var supId);

            var r = table.NewRow();
            r["source_id"]      = sourceId > 0 ? sourceId : DBNull.Value;
            r["Secteur_Code"]   = sector;
            r["ID_OF_Source"]   = idOf;
            r["Date_Cpt"]       = dateCpt;
            r["Num_OF"]         = TryGet(row, "Num_OF").ToString() is { Length: > 0 } s ? s : idOf.ToString();
            r["Periode"]        = TryGet(row, "Periode");
            r["Equipe"]         = TryGet(row, "Equipe");
            r["PDC_ID"]         = pdcId > 0 ? pdcId : DBNull.Value;
            r["Gamme_ID"]       = gammeId > 0 ? gammeId : DBNull.Value;
            r["Superviseur_ID"] = supId > 0 ? supId : DBNull.Value;
            r["NB_Regleur"]     = TryGetDouble(row, "NB_Regleur");
            r["NB_Operateur"]   = TryGetDouble(row, "NB_Operateur");
            r["Chafab"]         = TryGetDouble(row, "Chafab");
            foreach (var col in new[] { "TFONCT","TDNET","TDREU","TDPAU","TDSCH","TDMET",
                "TDMAP","TDMAI","TIENE","TIPER","TIQUA","TIMAT","TIMET","TIBOB",
                "NBCHGBOB","TPCHG","TPREG","TPOUT","TPONC","TPPAN","GRPAN","TAQRQC" })
                r[col] = TryGetDouble(row, col);
            r["NB_Pannes"]  = TryGetDouble(row, "NB_Pannes");
            r["Etat_Outil"] = TryGet(row, "Etat_Outil");
            r["UAP"]        = TryGet(row, "UAP");
            r["ZAP"]        = TryGet(row, "ZAP");
            table.Rows.Add(r);
        }

        // Quand on importe depuis une source enregistrée, on purge d'abord les données
        // existantes pour ce secteur (inclut les données legacy source_id = NULL)
        // pour éviter les doublons et garantir des données fraîches.
        if (sourceId > 0)
        {
            var del = sql.CreateCommand();
            del.CommandText = $"""
                DELETE FROM FACT_FAB_MOD       WHERE Secteur_Code = @s;
                DELETE FROM FACT_FAB_REBUT     WHERE Fabrication_ID IN (SELECT Fabrication_ID FROM FACT_FABRICATION WHERE Secteur_Code = @s);
                DELETE FROM FACT_FAB_REFERENCE WHERE Fabrication_ID IN (SELECT Fabrication_ID FROM FACT_FABRICATION WHERE Secteur_Code = @s);
                DELETE FROM FACT_FABRICATION   WHERE Secteur_Code = @s;
            """;
            del.Parameters.AddWithValue("@s", sector);
            await del.ExecuteNonQueryAsync();
            _logger.LogInformation("  Données existantes purgées pour secteur {Sector}", sector);
        }

        // Supprimer les OF déjà existants (pour import legacy sans sourceId)
        var existingIds = sourceId > 0
            ? new HashSet<int>()  // tout a été purgé, rien à filtrer
            : await LoadExistingIds(sql, sector);

        var newRows = table.AsEnumerable()
            .Where(r => !existingIds.Contains((int)r["ID_OF_Source"]))
            .ToList();

        if (newRows.Count == 0)
        {
            _logger.LogInformation("  FACT_FABRICATION {Sector}: 0 nouvelles lignes (tous existent deja) — enfants ignores", sector);
            return fabMap;
        }

        var toInsert = newRows.CopyToDataTable();

        using var bulk = new SqlBulkCopy(sql) { DestinationTableName = "dbo.FACT_FABRICATION", BulkCopyTimeout = 300, BatchSize = 2000 };
        foreach (DataColumn col in toInsert.Columns)
            bulk.ColumnMappings.Add(col.ColumnName, col.ColumnName);
        await bulk.WriteToServerAsync(toInsert);

        AddRows(toInsert.Rows.Count);
        _logger.LogInformation("  FACT_FABRICATION {Sector}: +{N} lignes", sector, toInsert.Rows.Count);

        // Charger la map idOf → Fabrication_ID pour FACT_FAB_MOD
        fabMap = await LoadLookupInt(sql, $"SELECT ID_OF_Source, Fabrication_ID FROM FACT_FABRICATION WHERE Secteur_Code='{sector}'");
        return fabMap;
    }

    // ── FACT_FAB_MOD ──────────────────────────────────────────────────────

    private async Task ImportMod(SqlConnection sql, string oleConnStr, string sector, Dictionary<int, int> fabMap)
    {
        var dt = ReadAccessTable(oleConnStr, "T02_FAB_MOD");
        if (dt is null || fabMap.Count == 0) return;

        var table = new DataTable();
        table.Columns.Add("Fabrication_ID", typeof(int));
        table.Columns.Add("Secteur_Code",   typeof(string));
        table.Columns.Add("ID_MOD_Source",  typeof(int));
        table.Columns.Add("Matricule",      typeof(string));
        table.Columns.Add("Type_MOD",       typeof(string));
        table.Columns.Add("Fonction",       typeof(string));

        foreach (DataRow row in dt.Rows)
        {
            if (!int.TryParse(row["Lien_ID_OF"]?.ToString(), out var lienOf)) continue;
            if (!fabMap.TryGetValue(lienOf, out var fabId)) continue;
            if (!int.TryParse(row["ID_MOD"]?.ToString(), out var idMod)) continue;

            var r = table.NewRow();
            r["Fabrication_ID"] = fabId;
            r["Secteur_Code"]   = sector;
            r["ID_MOD_Source"]  = idMod;
            r["Matricule"]      = TruncStr(TryGet(row, "Matricule").ToString(), 4);
            r["Type_MOD"]       = TruncStr(TryGet(row, "Type_MOD").ToString(), 3);
            r["Fonction"]       = TruncStr(TryGet(row, "Fonction").ToString(), 20);
            table.Rows.Add(r);
        }

        if (table.Rows.Count == 0) return;

        using var bulk = new SqlBulkCopy(sql) { DestinationTableName = "dbo.FACT_FAB_MOD", BulkCopyTimeout = 300, BatchSize = 2000 };
        foreach (DataColumn col in table.Columns)
            bulk.ColumnMappings.Add(col.ColumnName, col.ColumnName);
        await bulk.WriteToServerAsync(table);

        AddRows(table.Rows.Count);
        _logger.LogInformation("  FACT_FAB_MOD {Sector}: +{N} lignes", sector, table.Rows.Count);
    }

    // ── DIM_CALENDRIER ──────────────────────────────────────────────────

    /// <summary>
    /// Auto-insère les secteurs manquants dans DIM_SECTEUR pour éviter les erreurs FK.
    /// </summary>
    /// <summary>
    /// Ajoute la colonne source_id (INT NULL) dans les tables de production si elle n'existe pas.
    /// </summary>
    private async Task EnsureSourceColumns(string connStr)
    {
        using var sql = new SqlConnection(connStr);
        await sql.OpenAsync();

        var tables = new[] { "FACT_FABRICATION", "DIM_PDC", "DIM_GAMME", "DIM_SUPERVISEUR", "DIM_SECTEUR", "DIM_CALENDRIER" };
        foreach (var tbl in tables)
        {
            var cmd = sql.CreateCommand();
            cmd.CommandText = $"""
                IF NOT EXISTS (
                    SELECT 1 FROM sys.columns
                    WHERE object_id = OBJECT_ID('{tbl}') AND name = 'source_id'
                )
                    ALTER TABLE [{tbl}] ADD source_id INT NULL;
            """;
            await cmd.ExecuteNonQueryAsync();
        }
        _logger.LogDebug("EnsureSourceColumns: colonnes source_id vérifiées.");
    }

    private async Task EnsureSectorsExist(string connStr, List<(string code, string activiteCode, int sourceId)> sectors)
    {
        using var sql = new SqlConnection(connStr);
        await sql.OpenAsync();

        // S'assurer que DIM_ACTIVITE contient les activités référencées
        foreach (var activite in sectors.Select(s => s.activiteCode).Distinct())
        {
            var cmdAct = sql.CreateCommand();
            cmdAct.CommandText = """
                IF NOT EXISTS (SELECT 1 FROM DIM_ACTIVITE WHERE Activite_Code = @a)
                INSERT INTO DIM_ACTIVITE (Activite_Code, Activite_Libelle)
                VALUES (@a, CASE @a WHEN 'ASS' THEN 'Assemblage' WHEN 'EMB' THEN 'Emboutissage' ELSE @a END)
            """;
            cmdAct.Parameters.AddWithValue("@a", activite);
            await cmdAct.ExecuteNonQueryAsync();
        }

        // Insérer les secteurs manquants avec le bon Activite_Code
        foreach (var (code, activiteCode, sourceId) in sectors)
        {
            var cmd = sql.CreateCommand();
            cmd.CommandText = """
                IF NOT EXISTS (SELECT 1 FROM DIM_SECTEUR WHERE Secteur_Code = @c)
                INSERT INTO DIM_SECTEUR (Secteur_Code, Secteur_Libelle, Activite_Code, source_id)
                VALUES (@c, @c, @a, @sid)
            """;
            cmd.Parameters.AddWithValue("@c", code);
            cmd.Parameters.AddWithValue("@a", activiteCode);
            cmd.Parameters.AddWithValue("@sid", sourceId > 0 ? (object)sourceId : DBNull.Value);
            var rows = await cmd.ExecuteNonQueryAsync();
            if (rows > 0)
                _logger.LogInformation("  DIM_SECTEUR: nouveau secteur '{Code}' ({Activite}) auto-enregistre", code, activiteCode);
        }
    }

    private async Task ImportCalendrier(string connStr, string folder, int sourceId)
    {
        using var sql = new SqlConnection(connStr);
        await sql.OpenAsync();

        // Découverte dynamique des fichiers COMUN (num = "00")
        var comunFiles = new List<(string filePath, string type)>();
        foreach (var file in Directory.GetFiles(folder, "*.accdb"))
        {
            var parsed = ParseSectorFile(Path.GetFileNameWithoutExtension(file));
            if (parsed is null) continue;
            if (parsed.Value.num == "00" && parsed.Value.code.Equals("COMUN", StringComparison.OrdinalIgnoreCase))
                comunFiles.Add((file, parsed.Value.type));
        }

        int total = 0;
        foreach (var (filePath, type) in comunFiles)
        {
            var tableName = $"TCALENDRIER_{type}00";

            var oleConnStr = $"Provider=Microsoft.ACE.OLEDB.12.0;Data Source={filePath};";
            var dt = ReadAccessTable(oleConnStr, tableName);
            if (dt is null) continue;

            // Détecter le nom de la colonne date (peut varier selon le fichier)
            var dateCol = FirstCol(dt, "Date", "Date_Calendrier", "DATE_CAL", "DATE", "Dt");
            if (dateCol is null)
            {
                // Prendre la première colonne de type DateTime ou qui ressemble à une date
                dateCol = dt.Columns.Cast<DataColumn>()
                    .FirstOrDefault(c => c.DataType == typeof(DateTime) ||
                                        c.ColumnName.Contains("date", StringComparison.OrdinalIgnoreCase))
                    ?.ColumnName;
            }
            if (dateCol is null)
            {
                _logger.LogWarning("  Colonne date introuvable dans {Table}. Colonnes: {Cols}",
                    tableName, string.Join(", ", dt.Columns.Cast<DataColumn>().Select(c => c.ColumnName)));
                continue;
            }
            _logger.LogInformation("  Colonne date detectee: '{Col}'", dateCol);

            foreach (DataRow row in dt.Rows)
            {
                if (!DateTime.TryParse(row[dateCol]?.ToString(), out var date)) continue;

                var cmd = sql.CreateCommand();
                cmd.CommandText = """
                    IF NOT EXISTS (SELECT 1 FROM DIM_CALENDRIER WHERE Date_Calendrier=@d)
                    INSERT INTO DIM_CALENDRIER (Date_Calendrier,Jour_Semaine,Type_Jour,Semaine,Mois,Trimestre,Annee,Conca,Commentaire_Jour,source_id)
                    VALUES (@d,@js,@tj,@sem,@m,@tri,@an,@co,@cj,@sid)
                """;
                cmd.Parameters.AddWithValue("@d",   DateOnly.FromDateTime(date));
                cmd.Parameters.AddWithValue("@js",  TryGet(row, "Jour_Semaine"));
                cmd.Parameters.AddWithValue("@tj",  TryGet(row, "Type_Jour"));
                cmd.Parameters.AddWithValue("@sem", TryGet(row, "Semaine"));
                cmd.Parameters.AddWithValue("@m",   TryGet(row, "Mois"));
                cmd.Parameters.AddWithValue("@tri", TryGet(row, "Trimestre"));
                cmd.Parameters.AddWithValue("@an",  TryGet(row, "Annee"));
                cmd.Parameters.AddWithValue("@co",  TryGet(row, "Conca"));
                cmd.Parameters.AddWithValue("@cj",  TryGet(row, "Commentaire_Jour"));
                cmd.Parameters.AddWithValue("@sid", sourceId > 0 ? (object)sourceId : DBNull.Value);
                await cmd.ExecuteNonQueryAsync();
                total++;
            }
            _logger.LogInformation("  DIM_CALENDRIER depuis {File}: {N} jours", Path.GetFileName(filePath), dt.Rows.Count);
        }
        AddRows(total);
    }

    // ── FACT_FAB_REFERENCE ──────────────────────────────────────────────

    private async Task ImportReference(SqlConnection sql, string oleConnStr, string sector, Dictionary<int, int> fabMap)
    {
        var dt = ReadAccessTable(oleConnStr, "T01_FAB");
        if (dt is null || fabMap.Count == 0) return;

        var table = new DataTable();
        table.Columns.Add("Fabrication_ID",    typeof(int));
        table.Columns.Add("Num_Reference",     typeof(byte));
        table.Columns.Add("Article_Reference", typeof(string));
        table.Columns.Add("Quantite_Produite", typeof(double));

        foreach (DataRow row in dt.Rows)
        {
            if (!int.TryParse(row["ID_OF"]?.ToString(), out var idOf)) continue;
            if (!fabMap.TryGetValue(idOf, out var fabId)) continue;

            for (byte i = 1; i <= 5; i++)
            {
                var refCol = $"Ref{i}";
                var qteCol = $"Qte{i}";

                if (!dt.Columns.Contains(refCol)) break;
                var refVal = row[refCol]?.ToString()?.Trim();
                if (string.IsNullOrEmpty(refVal)) continue;

                double.TryParse(row.Table.Columns.Contains(qteCol) ? row[qteCol]?.ToString() : "0", out var qte);
                if (qte == 0) continue;

                var r = table.NewRow();
                r["Fabrication_ID"]    = fabId;
                r["Num_Reference"]     = i;
                r["Article_Reference"] = refVal;
                r["Quantite_Produite"] = qte;
                table.Rows.Add(r);
            }
        }

        if (table.Rows.Count == 0) return;

        using var bulk = new SqlBulkCopy(sql) { DestinationTableName = "dbo.FACT_FAB_REFERENCE", BulkCopyTimeout = 300, BatchSize = 2000 };
        foreach (DataColumn col in table.Columns)
            bulk.ColumnMappings.Add(col.ColumnName, col.ColumnName);
        await bulk.WriteToServerAsync(table);

        AddRows(table.Rows.Count);
        _logger.LogInformation("  FACT_FAB_REFERENCE {Sector}: +{N} lignes", sector, table.Rows.Count);
    }

    // ── FACT_FAB_REBUT ──────────────────────────────────────────────────

    private async Task ImportRebut(SqlConnection sql, string oleConnStr, string sector, Dictionary<int, int> fabMap)
    {
        var dt = ReadAccessTable(oleConnStr, "T01_FAB");
        if (dt is null || fabMap.Count == 0) return;

        // Format Access: RE{XX}_{Y} avec XX=type rebut (01-12), Y=num reference (1-5)
        var table = new DataTable();
        table.Columns.Add("Fabrication_ID", typeof(int));
        table.Columns.Add("Type_Rebut",     typeof(byte));
        table.Columns.Add("Num_Reference",  typeof(byte));
        table.Columns.Add("Quantite_Rebut", typeof(double));

        int totalCols = 0;
        foreach (DataRow row in dt.Rows)
        {
            if (!int.TryParse(row["ID_OF"]?.ToString(), out var idOf)) continue;
            if (!fabMap.TryGetValue(idOf, out var fabId)) continue;

            for (byte numRef = 1; numRef <= 5; numRef++)
            {
                for (byte typeRebut = 1; typeRebut <= 12; typeRebut++)
                {
                    var colName = $"RE{typeRebut:D2}_{numRef}";
                    if (!dt.Columns.Contains(colName)) continue;
                    if (totalCols == 0) totalCols++;

                    double.TryParse(row[colName]?.ToString(), out var qte);
                    if (qte <= 0) continue;

                    var r = table.NewRow();
                    r["Fabrication_ID"] = fabId;
                    r["Type_Rebut"]     = typeRebut;
                    r["Num_Reference"]  = numRef;
                    r["Quantite_Rebut"] = qte;
                    table.Rows.Add(r);
                }
            }
        }

        _logger.LogInformation("  FACT_FAB_REBUT {Sector}: {N} lignes preparees (colonnes RE detectees: {Ok})", sector, table.Rows.Count, totalCols > 0);

        if (table.Rows.Count == 0) return;

        try
        {
            using var bulk = new SqlBulkCopy(sql) { DestinationTableName = "dbo.FACT_FAB_REBUT", BulkCopyTimeout = 300, BatchSize = 2000 };
            foreach (DataColumn col in table.Columns)
                bulk.ColumnMappings.Add(col.ColumnName, col.ColumnName);
            await bulk.WriteToServerAsync(table);

            AddRows(table.Rows.Count);
            _logger.LogInformation("  FACT_FAB_REBUT {Sector}: +{N} lignes inserees", sector, table.Rows.Count);
        }
        catch (Exception ex)
        {
            _logger.LogError("  FACT_FAB_REBUT {Sector}: ERREUR BulkCopy: {Err}", sector, ex.Message);
        }
    }

    // ── Helpers ───────────────────────────────────────────────────────────

    private DataTable? ReadAccessTable(string oleConnStr, string tableName)
    {
        try
        {
            using var conn = new OleDbConnection(oleConnStr);
            conn.Open();
            using var cmd = new OleDbCommand($"SELECT * FROM [{tableName}]", conn);
            using var adapter = new OleDbDataAdapter(cmd);
            var dt = new DataTable();
            adapter.Fill(dt);
            return dt.Rows.Count > 0 ? dt : null;
        }
        catch (Exception ex)
        {
            _logger.LogWarning("Table {Table} non trouvée: {Msg}", tableName, ex.Message);
            return null;
        }
    }

    private static async Task<Dictionary<string, int>> LoadLookup(SqlConnection sql, string query)
    {
        var map = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
        using var cmd = new SqlCommand(query, sql);
        using var reader = await cmd.ExecuteReaderAsync();
        while (await reader.ReadAsync())
        {
            var key = reader.GetString(0);
            var val = reader.GetInt32(1);
            map.TryAdd(key, val);
        }
        return map;
    }

    private static async Task<Dictionary<int, int>> LoadLookupInt(SqlConnection sql, string query)
    {
        var map = new Dictionary<int, int>();
        using var cmd = new SqlCommand(query, sql);
        using var reader = await cmd.ExecuteReaderAsync();
        while (await reader.ReadAsync())
            map.TryAdd(reader.GetInt32(0), reader.GetInt32(1));
        return map;
    }

    private static async Task<HashSet<int>> LoadExistingIds(SqlConnection sql, string sector)
    {
        var set = new HashSet<int>();
        using var cmd = new SqlCommand($"SELECT ID_OF_Source FROM FACT_FABRICATION WHERE Secteur_Code='{sector}'", sql);
        using var reader = await cmd.ExecuteReaderAsync();
        while (await reader.ReadAsync()) set.Add(reader.GetInt32(0));
        return set;
    }

    private static string? FirstCol(DataTable dt, params string[] names)
    {
        foreach (var n in names)
            if (dt.Columns.Contains(n)) return n;
        return null;
    }

    private static string? FindColumn(DataTable dt, params string[] candidates)
    {
        foreach (var name in candidates)
            if (dt.Columns.Contains(name)) return name;
        return null;
    }

    private static object TryGet(DataRow row, string col)
        => row.Table.Columns.Contains(col) && row[col] != DBNull.Value ? row[col] : DBNull.Value;

    private static object TryGetFloat(DataRow row, string col)
    {
        if (!row.Table.Columns.Contains(col) || row[col] == DBNull.Value) return DBNull.Value;
        var s = row[col].ToString()?.Replace(',', '.');
        return double.TryParse(s, NumberStyles.Any, CultureInfo.InvariantCulture, out var v) ? v : DBNull.Value;
    }

    private static object TryGetDouble(DataRow row, string col)
    {
        if (!row.Table.Columns.Contains(col) || row[col] == DBNull.Value) return DBNull.Value;
        var s = row[col].ToString()?.Replace(',', '.');
        return double.TryParse(s, NumberStyles.Any, CultureInfo.InvariantCulture, out var v) ? v : DBNull.Value;
    }

    private static string TruncStr(string? s, int max)
        => string.IsNullOrEmpty(s) ? "" : s.Length <= max ? s : s[..max];

    private void AddRows(int n)
    {
        lock (_lock) { _state.TotalRows += n; }
    }
}
