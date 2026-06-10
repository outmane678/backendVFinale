namespace backendVFinale.DTOs.Gamme;

public class GammeDto
{
    public int     GammeId     { get; set; }
    public string  SecteurCode { get; set; } = null!;
    public string? IdGamme     { get; set; }
    public string? Projet       { get; set; }
    public string? ArticleIntra1 { get; set; }
    public string? Op           { get; set; }
    public string? Categorie    { get; set; }
    public string? Uap          { get; set; }
    public string? Zap          { get; set; }
    public double? Cadence      { get; set; }
}
