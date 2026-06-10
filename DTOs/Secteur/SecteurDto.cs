namespace backendVFinale.DTOs.Secteur;

public class SecteurDto
{
    public string SecteurCode    { get; set; } = null!;
    public string SecteurLibelle { get; set; } = null!;
    public string ActiviteCode   { get; set; } = null!;
    public string? Activite      { get; set; }
    public int    NbOf           { get; set; }
}

public class SecteurDetailDto : SecteurDto
{
    public int NbPdc        { get; set; }
    public int NbGamme      { get; set; }
    public int NbSuperviseur { get; set; }
}
