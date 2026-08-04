using System.Runtime.Versioning;
using backendVFinale.Data;
using backendVFinale.Repositories.Implementations;
using backendVFinale.Repositories.Interfaces;
using backendVFinale.Services;
using backendVFinale.Services.Implementations;
using backendVFinale.Services.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace backendVFinale.Config;

public static class DependencyInjection
{
    public static IServiceCollection AddDatabase(this IServiceCollection services, IConfiguration config)
    {
        services.AddDbContext<GmdDbContext>(options =>
            options.UseSqlServer(config.GetConnectionString("GmdProject")));
        return services;
    }

    public static IServiceCollection AddRepositories(this IServiceCollection services, IConfiguration config)
    {
        // ── Star-schema (EF Core) ─────────────────────────────────────────
        services.AddScoped<IFabricationRepository, FabricationRepository>();
        services.AddScoped<ISecteurRepository, SecteurRepository>();
        services.AddScoped<IPdcRepository, PdcRepository>();
        services.AddScoped<IGammeRepository, GammeRepository>();
        services.AddScoped<ICalendrierRepository, CalendrierRepository>();
        services.AddScoped<IImportLogRepository, ImportLogRepository>();
        services.AddScoped<ISourceRepository, SourceRepository>();
        services.AddScoped<ICredentialRepository, CredentialRepository>();
        services.AddScoped<IDataDictionaryRepository, DataDictionaryRepository>();

        // ── Options partagées (connection strings Production + Pointage) ──
        bool useTest = config.GetValue<bool>("ImportScheduler:UseTestDb");
        services.AddSingleton(new GmdOptions
        {
            ProductionConn = config.GetConnectionString(useTest ? "GmdTest" : "GmdProject")
                             ?? throw new InvalidOperationException("ConnectionString 'GmdProject'/'GmdTest' manquante."),
            PointageConn   = config.GetConnectionString("PointageDb")
                             ?? throw new InvalidOperationException("ConnectionString 'PointageDb' manquante.")
        });

        // ── Repositories ADO.NET (Production + Pointage + Snapshot) ──────
        services.AddSingleton<IProductionRepository, ProductionRepository>();
        services.AddSingleton<IPointageRepository, PointageRepository>();
        services.AddSingleton<ISnapshotRepository, SnapshotRepository>();

        return services;
    }

    public static IServiceCollection AddAppServices(this IServiceCollection services)
    {
        // ── Services GMD_PROJECT (star-schema) ────────────────────────────
        services.AddScoped<IFabricationService, FabricationService>();
        services.AddScoped<ISecteurService, SecteurService>();
        services.AddScoped<IPdcService, PdcService>();
        services.AddScoped<IGammeService, GammeService>();
        services.AddScoped<ICalendrierService, CalendrierService>();
        services.AddScoped<IImportLogService, ImportLogService>();
        services.AddScoped<ISourceService, SourceService>();
        services.AddScoped<ICredentialService, CredentialService>();
        services.AddScoped<IDataDictionaryService, DataDictionaryService>();

        // ── Import pipeline (OleDb Access — Windows uniquement) ─────────────
        services.AddWindowsImportServices();

        // ── Fusion Production × Pointage ──────────────────────────────────
        // SnapshotService : singleton (flag _tablesReady + SemaphoreSlim de build)
        // Il résout IMergeService via IServiceScopeFactory pour éviter la dépendance circulaire.
        services.AddSingleton<ISnapshotService, SnapshotService>();

        // MergeService : scoped (dépend de ISnapshotService singleton → OK)
        services.AddScoped<IMergeService, MergeService>();

        services.AddScoped<IAnalyticsService, AnalyticsService>();
        services.AddScoped<ISavedAnalysisService, SavedAnalysisService>();

        // ── External API services ─────────────────────────────────────────
        services.AddScoped<IHrLinkService, HrLinkService>();

        return services;
    }

    [SupportedOSPlatform("windows")]
    private static IServiceCollection AddWindowsImportServices(this IServiceCollection services)
    {
        services.AddSingleton<AccessImportService>();
        services.AddSingleton<ImportSchedulerService>();
        services.AddHostedService(sp => sp.GetRequiredService<ImportSchedulerService>());
        return services;
    }
}
