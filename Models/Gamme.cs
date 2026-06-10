namespace backendVFinale.Models;

public class Gamme
{
    public int GammeId { get; set; }
    public string SecteurCode { get; set; } = null!;
    public string IdGamme { get; set; } = null!;
    public string? Projet { get; set; }
    public string? ArticleIntra1 { get; set; }
    public string? ArticleIntra2 { get; set; }
    public string? ArticleIntra3 { get; set; }
    public string? ArticleIntra4 { get; set; }
    public string? ArticleIntra5 { get; set; }
    public string? Op { get; set; }
    public string? Categorie { get; set; }
    public string? IdPdc { get; set; }
    public string? Uap { get; set; }
    public string? Uet { get; set; }
    public string? Zap { get; set; }
    public string? Mod { get; set; }
    public string? IdOutil { get; set; }
    public string? NDossier { get; set; }
    public double? CadenceCharge { get; set; }
    public double? Cadence { get; set; }
    public double? EmprOutil { get; set; }
    public double? EmprRef { get; set; }
    public double? PrxStand { get; set; }
    public string? BaseSaisiActive { get; set; }

    public Secteur SecteurNav { get; set; } = null!;
    public ICollection<Fabrication> Fabrications { get; set; } = [];
}
