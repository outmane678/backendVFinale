namespace backendVFinale.DTOs.Import;

public class ImportRequestDto
{
    public string? Folder { get; set; }
    public string? Sector { get; set; }
    /// <summary>Import une seule source par son ID</summary>
    public int? SourceId { get; set; }
}
