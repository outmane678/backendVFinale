namespace backendVFinale.DTOs.Diagnostic;

public class DiagnosticResultDto
{
    public List<DiagnosticSampleDto> Production { get; set; } = [];
    public List<DiagnosticSampleDto> Pointage   { get; set; } = [];
}

public class DiagnosticSampleDto
{
    public string? Matricule { get; set; }
    public string? Date      { get; set; }
    public int     Length    { get; set; }
    public string? Error     { get; set; }
}
