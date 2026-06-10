namespace backendVFinale.DTOs.Fabrication;

public class FabricationFilterDto
{
    public string? Secteur   { get; set; }
    public string? Activite  { get; set; }
    public DateOnly? DateFrom { get; set; }
    public DateOnly? DateTo   { get; set; }
    public int Page     { get; set; } = 1;
    public int PageSize { get; set; } = 50;
}
