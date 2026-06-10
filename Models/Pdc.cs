namespace backendVFinale.Models;

public class Pdc
{
    public int PdcId { get; set; }
    public string SecteurCode { get; set; } = null!;
    public string PdcProd { get; set; } = null!;
    public string? PdcSap { get; set; }
    public double? Chafab { get; set; }
    public string? Secteur { get; set; }
    public string? Zap { get; set; }
    public string? CodeZap { get; set; }
    public string? Uap { get; set; }
    public string? Type { get; set; }
    public string? Designation { get; set; }
    public double? Qte { get; set; }
    public double? Taux { get; set; }
    public bool? Etat { get; set; }
    public double? Objectif { get; set; }

    public Secteur SecteurNav { get; set; } = null!;
    public ICollection<Fabrication> Fabrications { get; set; } = [];
}
