namespace backendVFinale.DTOs.Pdc;

public class PdcDto
{
    public int     PdcId       { get; set; }
    public string  SecteurCode { get; set; } = null!;
    public string? PdcProd     { get; set; }
    public string? PdcSap      { get; set; }
    public string? Uap         { get; set; }
    public string? Zap         { get; set; }
    public string? Designation { get; set; }
    public double? Qte         { get; set; }
    public double? Taux        { get; set; }
    public double? Objectif    { get; set; }
}
