namespace backendVFinale.Models;

public class DataDictionary
{
    public int DataDictionaryID { get; set; }
    public DateTime EntryDate { get; set; }
    public string? EntryBy { get; set; }
    public string PlantCode { get; set; } = string.Empty;
    public string Purpose { get; set; } = string.Empty;
    public string SourceSystem { get; set; } = string.Empty;
    public string SourceValue { get; set; } = string.Empty;
    public string DepartmentName { get; set; } = string.Empty;
    public bool IsActive { get; set; }
    public string? Notes { get; set; }
    public DateTime? UpdatedDate { get; set; }
}
