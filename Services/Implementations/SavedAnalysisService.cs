using System.Text.Json;
using backendVFinale.DTOs.SavedAnalysis;
using backendVFinale.Services.Interfaces;
using Microsoft.Data.SqlClient;

namespace backendVFinale.Services.Implementations;

/// <summary>
/// Stocke les analyses sauvegardées dans GMD_PROJECT (table SavedAnalyses).
/// Équivalent du stockage JSON en Node.js, migré vers SQL Server.
/// </summary>
public class SavedAnalysisService : ISavedAnalysisService
{
    private readonly string _connStr;
    private readonly ILogger<SavedAnalysisService> _logger;
    private bool _tableReady;

    public SavedAnalysisService(IConfiguration config, ILogger<SavedAnalysisService> logger)
    {
        var useTest = config.GetValue<bool>("ImportScheduler:UseTestDb");
        _connStr = (useTest
                        ? config.GetConnectionString("GmdTest")
                        : config.GetConnectionString("GmdProject"))
                    ?? throw new InvalidOperationException("ConnectionString 'GmdProject'/'GmdTest' manquante.");
        _logger = logger;
    }

    private async Task EnsureTableAsync()
    {
        if (_tableReady) return;
        using var conn = new SqlConnection(_connStr);
        await conn.OpenAsync();
        using var cmd = new SqlCommand(@"
            IF NOT EXISTS (SELECT * FROM sys.tables WHERE name = 'SavedAnalyses')
            CREATE TABLE SavedAnalyses (
                Id          NVARCHAR(30)    PRIMARY KEY,
                Titre       NVARCHAR(100)   NOT NULL,
                Description NVARCHAR(500)   NULL,
                StartDate   NVARCHAR(20)    NULL,
                EndDate     NVARCHAR(20)    NULL,
                Filters     NVARCHAR(MAX)   NULL,
                Meta        NVARCHAR(MAX)   NULL,
                Kpis        NVARCHAR(MAX)   NULL,
                Analyses    NVARCHAR(MAX)   NULL,
                Insights    NVARCHAR(MAX)   NULL,
                Stats       NVARCHAR(MAX)   NULL,
                SavedAt     DATETIME2       NOT NULL DEFAULT GETUTCDATE()
            );", conn) { CommandTimeout = 30 };
        await cmd.ExecuteNonQueryAsync();
        _tableReady = true;
    }

    public async Task<List<SavedAnalysisDto>> GetAllAsync()
    {
        await EnsureTableAsync();
        using var conn = new SqlConnection(_connStr);
        await conn.OpenAsync();
        using var cmd = new SqlCommand(
            "SELECT Id, Titre, Description, StartDate, EndDate, Filters, Meta, Kpis, Analyses, Insights, Stats, SavedAt FROM SavedAnalyses ORDER BY SavedAt DESC",
            conn) { CommandTimeout = 30 };
        using var reader = await cmd.ExecuteReaderAsync();
        var result = new List<SavedAnalysisDto>();
        while (await reader.ReadAsync())
            result.Add(MapRow(reader));
        return result;
    }

    public async Task<SavedAnalysisDto?> GetByIdAsync(string id)
    {
        await EnsureTableAsync();
        using var conn = new SqlConnection(_connStr);
        await conn.OpenAsync();
        using var cmd = new SqlCommand(
            "SELECT Id, Titre, Description, StartDate, EndDate, Filters, Meta, Kpis, Analyses, Insights, Stats, SavedAt FROM SavedAnalyses WHERE Id = @id",
            conn) { CommandTimeout = 30 };
        cmd.Parameters.AddWithValue("@id", id);
        using var reader = await cmd.ExecuteReaderAsync();
        return await reader.ReadAsync() ? MapRow(reader) : null;
    }

    public async Task<SavedAnalysisDto> CreateAsync(SaveAnalysisRequestDto req)
    {
        await EnsureTableAsync();
        string id      = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds().ToString();
        string savedAt = DateTime.UtcNow.ToString("o");

        var dto = new SavedAnalysisDto
        {
            Id          = id,
            Titre       = req.Titre.Length > 100 ? req.Titre[..100] : req.Titre,
            Description = (req.Description ?? "").Length > 500 ? (req.Description ?? "")[..500] : (req.Description ?? ""),
            StartDate   = req.StartDate,
            EndDate     = req.EndDate,
            Filters     = req.Filters,
            Meta        = req.Meta,
            Kpis        = req.Kpis,
            Analyses    = req.Analyses,
            Insights    = req.Insights,
            Stats       = req.Stats,
            SavedAt     = savedAt
        };

        using var conn = new SqlConnection(_connStr);
        await conn.OpenAsync();
        using var cmd = new SqlCommand(@"
            INSERT INTO SavedAnalyses (Id, Titre, Description, StartDate, EndDate, Filters, Meta, Kpis, Analyses, Insights, Stats, SavedAt)
            VALUES (@id, @titre, @description, @startDate, @endDate, @filters, @meta, @kpis, @analyses, @insights, @stats, @savedAt)",
            conn) { CommandTimeout = 30 };
        cmd.Parameters.AddWithValue("@id",          id);
        cmd.Parameters.AddWithValue("@titre",       dto.Titre);
        cmd.Parameters.AddWithValue("@description", dto.Description);
        cmd.Parameters.AddWithValue("@startDate",   dto.StartDate);
        cmd.Parameters.AddWithValue("@endDate",     dto.EndDate);
        cmd.Parameters.AddWithValue("@filters",     Serialize(dto.Filters));
        cmd.Parameters.AddWithValue("@meta",        Serialize(dto.Meta));
        cmd.Parameters.AddWithValue("@kpis",        Serialize(dto.Kpis));
        cmd.Parameters.AddWithValue("@analyses",    Serialize(dto.Analyses));
        cmd.Parameters.AddWithValue("@insights",    Serialize(dto.Insights));
        cmd.Parameters.AddWithValue("@stats",       Serialize(dto.Stats));
        cmd.Parameters.AddWithValue("@savedAt",     savedAt);
        await cmd.ExecuteNonQueryAsync();

        _logger.LogInformation("Analyse sauvegardée: {Id} — \"{Titre}\"", id, dto.Titre);
        return dto;
    }

    public async Task<SavedAnalysisDto?> UpdateAsync(string id, UpdateAnalysisRequestDto req)
    {
        await EnsureTableAsync();
        var existing = await GetByIdAsync(id);
        if (existing == null) return null;

        var updates = new List<string>();
        if (req.Titre       != null) { existing.Titre       = req.Titre.Length > 100 ? req.Titre[..100] : req.Titre;                         updates.Add("Titre = @titre"); }
        if (req.Description != null) { existing.Description = req.Description.Length > 500 ? req.Description[..500] : req.Description; updates.Add("Description = @desc"); }

        if (updates.Count == 0) return existing;

        using var conn = new SqlConnection(_connStr);
        await conn.OpenAsync();
        using var cmd = new SqlCommand($"UPDATE SavedAnalyses SET {string.Join(", ", updates)} WHERE Id = @id", conn)
        { CommandTimeout = 30 };
        cmd.Parameters.AddWithValue("@id",    id);
        if (req.Titre       != null) cmd.Parameters.AddWithValue("@titre", existing.Titre);
        if (req.Description != null) cmd.Parameters.AddWithValue("@desc",  existing.Description);
        await cmd.ExecuteNonQueryAsync();

        return existing;
    }

    public async Task<bool> DeleteAsync(string id)
    {
        await EnsureTableAsync();
        using var conn = new SqlConnection(_connStr);
        await conn.OpenAsync();
        using var cmd = new SqlCommand("DELETE FROM SavedAnalyses WHERE Id = @id", conn) { CommandTimeout = 30 };
        cmd.Parameters.AddWithValue("@id", id);
        int rows = await cmd.ExecuteNonQueryAsync();
        return rows > 0;
    }

    private static SavedAnalysisDto MapRow(SqlDataReader r) => new()
    {
        Id          = r.IsDBNull(0)  ? "" : r.GetString(0),
        Titre       = r.IsDBNull(1)  ? "" : r.GetString(1),
        Description = r.IsDBNull(2)  ? "" : r.GetString(2),
        StartDate   = r.IsDBNull(3)  ? "" : r.GetString(3),
        EndDate     = r.IsDBNull(4)  ? "" : r.GetString(4),
        Filters     = Deserialize(r.IsDBNull(5)  ? null : r.GetString(5)),
        Meta        = Deserialize(r.IsDBNull(6)  ? null : r.GetString(6)),
        Kpis        = Deserialize(r.IsDBNull(7)  ? null : r.GetString(7)),
        Analyses    = Deserialize(r.IsDBNull(8)  ? null : r.GetString(8)),
        Insights    = Deserialize(r.IsDBNull(9)  ? null : r.GetString(9)),
        Stats       = Deserialize(r.IsDBNull(10) ? null : r.GetString(10)),
        SavedAt     = r.IsDBNull(11) ? "" : r.GetDateTime(11).ToString("o"),
    };

    private static string Serialize(object? obj)
        => obj == null ? "null" : JsonSerializer.Serialize(obj);

    private static object? Deserialize(string? json)
    {
        if (string.IsNullOrEmpty(json) || json == "null") return null;
        try { return JsonSerializer.Deserialize<object>(json); }
        catch { return null; }
    }
}
