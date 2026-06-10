using backendVFinale.Config;
using backendVFinale.Data;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

builder.Services
    .AddDatabase(builder.Configuration)
    .AddRepositories(builder.Configuration)
    .AddAppServices()
    .AddJwtConfig(builder.Configuration)
    .AddCorsConfig()
    .AddSwaggerConfig()
    .AddHttpClient()
    .AddControllers();

var app = builder.Build();

// Auto-create IMPORT_LOG if not exists (non bloquant si la base est indisponible au démarrage)
try
{
    using var scope = app.Services.CreateScope();
    var db = scope.ServiceProvider.GetRequiredService<GmdDbContext>();
    db.Database.ExecuteSqlRaw("""
        IF NOT EXISTS (SELECT 1 FROM sys.tables WHERE name = 'IMPORT_LOG')
        CREATE TABLE dbo.IMPORT_LOG (
            Id INT IDENTITY(1,1) PRIMARY KEY,
            StartedAt DATETIME2 NOT NULL,
            FinishedAt DATETIME2 NULL,
            DurationMs INT NOT NULL DEFAULT 0,
            Status NVARCHAR(20) NOT NULL DEFAULT 'running',
            SectorsProcessed INT NOT NULL DEFAULT 0,
            TotalRowsInserted INT NOT NULL DEFAULT 0,
            Details NVARCHAR(1000) NULL,
            ErrorMessage NVARCHAR(2000) NULL,
            [Trigger] NVARCHAR(20) NOT NULL DEFAULT 'scheduler'
        );
    """);
}
catch (Exception ex)
{
    // Non bloquant : le serveur démarre même si GMD_PROJECT est temporairement inaccessible
    Console.WriteLine($"[WARN] IMPORT_LOG init ignorée (base inaccessible) : {ex.Message}");
}

// ── Au démarrage : si le snapshot existe mais n'a AUCUNE donnée RH (Nom IS NULL partout),
//    on le remet à 'empty' pour forcer un rebuild avec les nouvelles corrections.
_ = Task.Run(async () =>
{
    await Task.Delay(5_000); // Laisse le serveur démarrer
    try
    {
        using var scope = app.Services.CreateScope();
        var cfg  = scope.ServiceProvider.GetRequiredService<IConfiguration>();
        var log  = scope.ServiceProvider.GetRequiredService<ILogger<Program>>();

        bool useTest = cfg.GetValue<bool>("ImportScheduler:UseTestDb");
        var connStr  = useTest
            ? cfg.GetConnectionString("GmdTest")
            : cfg.GetConnectionString("GmdProject");

        using var conn = new SqlConnection(connStr);
        await conn.OpenAsync();

        // Vérifier si le snapshot a des lignes mais 0 données RH
        const string check = """
            SELECT
                (SELECT COUNT(*) FROM MergedDataSnapshot)            AS TotalRows,
                (SELECT COUNT(*) FROM MergedDataSnapshot WHERE Nom IS NOT NULL) AS RhRows,
                (SELECT TOP 1 Status FROM SnapshotMeta WHERE Id = 1) AS SnapshotStatus
            """;

        using var cmd = new SqlCommand(check, conn) { CommandTimeout = 15 };
        using var r   = await cmd.ExecuteReaderAsync();

        if (await r.ReadAsync())
        {
            int total    = r.IsDBNull(0) ? 0 : Convert.ToInt32(r[0]);
            int rhRows   = r.IsDBNull(1) ? 0 : Convert.ToInt32(r[1]);
            string? stat = r.IsDBNull(2) ? null : r.GetString(2);

            log.LogInformation("Startup check — Snapshot: {Total} lignes, {RH} avec données RH, status={S}",
                total, rhRows, stat ?? "null");

            if (total > 0 && rhRows == 0 && (stat == "ready" || stat == "error"))
            {
                r.Close();
                // Forcer un rebuild car les données RH manquent
                log.LogWarning("Snapshot sans données RH détecté — reset pour rebuild automatique");
                using var upd = new SqlCommand(
                    "UPDATE SnapshotMeta SET Status = 'empty' WHERE Id = 1", conn) { CommandTimeout = 10 };
                await upd.ExecuteNonQueryAsync();

                // Lancer le rebuild en arrière-plan
                await Task.Delay(2_000);
                var snapshot = scope.ServiceProvider.GetService<backendVFinale.Services.Interfaces.ISnapshotService>();
                if (snapshot != null)
                {
                    log.LogInformation("Lancement rebuild snapshot au démarrage...");
                    _ = snapshot.BuildAsync();
                }
            }
        }
    }
    catch (Exception ex)
    {
        // Non bloquant — juste un log
        app.Services.GetService<ILogger<Program>>()
            ?.LogWarning(ex, "Startup snapshot check échoué (non bloquant)");
    }
});

app.UseSwaggerConfig();
app.UseCors(CorsConfig.PolicyName);

// Serve frontend static files from ../frontend
var frontendPath = Path.Combine(builder.Environment.ContentRootPath, "..", "frontend");
if (Directory.Exists(frontendPath))
{
    app.UseDefaultFiles(new DefaultFilesOptions
    {
        FileProvider = new Microsoft.Extensions.FileProviders.PhysicalFileProvider(Path.GetFullPath(frontendPath))
    });
    app.UseStaticFiles(new StaticFileOptions
    {
        FileProvider = new Microsoft.Extensions.FileProviders.PhysicalFileProvider(Path.GetFullPath(frontendPath)),
        RequestPath = ""
    });
}

app.UseAuthentication();
app.UseAuthorization();
app.MapControllers();
app.MapGet("/health", () => Results.Ok(new { status = "OK", timestamp = DateTime.UtcNow }));

// SPA fallback: serve index.html for non-API routes
app.MapFallback(context =>
{
    if (context.Request.Path.StartsWithSegments("/api"))
    {
        context.Response.StatusCode = 404;
        return context.Response.WriteAsJsonAsync(new { error = "Route API introuvable" });
    }
    var indexPath = Path.Combine(Path.GetFullPath(frontendPath), "index.html");
    if (File.Exists(indexPath))
        return context.Response.SendFileAsync(indexPath);
    context.Response.StatusCode = 404;
    return Task.CompletedTask;
});

app.Run();
