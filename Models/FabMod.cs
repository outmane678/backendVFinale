namespace backendVFinale.Models;

public class FabMod
{
    public int ModId { get; set; }
    public int FabricationId { get; set; }
    public string SecteurCode { get; set; } = null!;
    public int IdModSource { get; set; }
    public string Matricule { get; set; } = null!;
    public string TypeMod { get; set; } = null!;
    public string Fonction { get; set; } = null!;

    public Fabrication Fabrication { get; set; } = null!;
    public Secteur SecteurNav { get; set; } = null!;
}
