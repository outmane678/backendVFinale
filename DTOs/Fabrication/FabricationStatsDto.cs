namespace backendVFinale.DTOs.Fabrication;

public class FabricationStatsDto
{
    public string  Secteur      { get; set; } = null!;
    public int     NbOf         { get; set; }
    public double? TotalTfonct  { get; set; }
    public double? TotalTdnet   { get; set; }
    public double? AvgOperateur { get; set; }
}
