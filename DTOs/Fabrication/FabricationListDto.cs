namespace backendVFinale.DTOs.Fabrication;

public class FabricationListDto
{
    public int      FabricationId { get; set; }
    public string   SecteurCode   { get; set; } = null!;
    public DateOnly DateCpt       { get; set; }
    public string   NumOf         { get; set; } = null!;
    public string?  Periode       { get; set; }
    public string?  Equipe        { get; set; }
    public string?  Pdc           { get; set; }
    public string?  Gamme         { get; set; }
    public string?  Superviseur   { get; set; }
    public double   Tfonct        { get; set; }
    public double   Tdnet         { get; set; }
    public double?  NbRegleur     { get; set; }
    public double?  NbOperateur   { get; set; }
}

public class FabricationListResponseDto
{
    public int                      Total    { get; set; }
    public int                      Page     { get; set; }
    public int                      PageSize { get; set; }
    public List<FabricationListDto> Items    { get; set; } = [];
}
