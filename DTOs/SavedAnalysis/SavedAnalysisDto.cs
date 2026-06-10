namespace backendVFinale.DTOs.SavedAnalysis;

public class SavedAnalysisDto
{
    public string  Id          { get; set; } = "";
    public string  Titre       { get; set; } = "";
    public string  Description { get; set; } = "";
    public string  StartDate   { get; set; } = "";
    public string  EndDate     { get; set; } = "";
    public object? Filters     { get; set; }
    public object? Meta        { get; set; }
    public object? Kpis        { get; set; }
    public object? Analyses    { get; set; }
    public object? Insights    { get; set; }
    public object? Stats       { get; set; }
    public string  SavedAt     { get; set; } = "";
}

public class SaveAnalysisRequestDto
{
    public string  Titre       { get; set; } = "";
    public string? Description { get; set; }
    public string  StartDate   { get; set; } = "";
    public string  EndDate     { get; set; } = "";
    public object? Filters     { get; set; }
    public object? Meta        { get; set; }
    public object? Kpis        { get; set; }
    public object? Analyses    { get; set; }
    public object? Insights    { get; set; }
    public object? Stats       { get; set; }
}

public class UpdateAnalysisRequestDto
{
    public string? Titre       { get; set; }
    public string? Description { get; set; }
}
