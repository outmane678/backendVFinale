namespace backendVFinale.DTOs;

public class DataDictionaryDto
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

public class CreateDataDictionaryDto
{
    public DateTime EntryDate { get; set; }
    public string? EntryBy { get; set; }
    public string PlantCode { get; set; } = string.Empty;
    public string Purpose { get; set; } = string.Empty;
    public string SourceSystem { get; set; } = string.Empty;
    public string SourceValue { get; set; } = string.Empty;
    public string DepartmentName { get; set; } = string.Empty;
    public bool IsActive { get; set; }
    public string? Notes { get; set; }
}

public class UpdateDataDictionaryDto
{
    public DateTime? EntryDate { get; set; }
    public string? EntryBy { get; set; }
    public string? PlantCode { get; set; }
    public string? Purpose { get; set; }
    public string? SourceSystem { get; set; }
    public string? SourceValue { get; set; }
    public string? DepartmentName { get; set; }
    public bool? IsActive { get; set; }
    public string? Notes { get; set; }
}
