namespace backendVFinale.DTOs.Merged;

public class MergedStatsDto
{
    public int    TotalRecords      { get; set; }
    public long   TotalProduction   { get; set; }
    public int    CountOperateur    { get; set; }
    public int    CountRegleur      { get; set; }
    public int    AbsentCount       { get; set; }
    public int    WithPointage      { get; set; }
    public int    RetardCount       { get; set; }
    public double AvgRetardMetier   { get; set; }
    public double TauxAbsence       { get; set; }
    public double AvgPresenceReelle { get; set; }
    // ── nouvelles stats production ─────────────────────────────────
    public double AvgTrs            { get; set; }
    public double TotalQuantiteRebut { get; set; }
    public double AvgTauxRebut      { get; set; }
    public double AvgPerformance    { get; set; }   // production / objectif * 100
    public double TotalPannes       { get; set; }
}

public class MergedPaginationDto
{
    public int Page       { get; set; }
    public int Limit      { get; set; }
    public int TotalRows  { get; set; }
    public int TotalPages { get; set; }
}

public class MergedMetaDto
{
    public string  Source          { get; set; } = "snapshot";
    public string? SnapshotBuiltAt { get; set; }
    public int     SnapshotRows    { get; set; }
    public long    DurationMs      { get; set; }
    public object? Filters         { get; set; }
    public string  GeneratedAt     { get; set; } = DateTime.UtcNow.ToString("o");
}

public class MergedDataResponseDto
{
    public bool                   Success    { get; set; } = true;
    public List<MergedDataRowDto> Data       { get; set; } = [];
    public MergedStatsDto?        Stats      { get; set; }
    public MergedPaginationDto?   Pagination { get; set; }
    public MergedMetaDto?         Meta       { get; set; }
}

public record ActiviteOptionDto(string Code, string Libelle);

public class MergedFiltersDto
{
    public List<string>           Equipes      { get; set; } = [];
    public List<string>           Fonctions    { get; set; } = [];
    public List<string>           Uaps         { get; set; } = [];
    public List<string>           Secteurs     { get; set; } = [];
    public List<string>           Departements { get; set; } = [];
    public List<string>           Superviseurs { get; set; } = [];
    public List<ActiviteOptionDto> Activites   { get; set; } = [];
}
