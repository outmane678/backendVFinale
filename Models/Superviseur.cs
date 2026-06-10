namespace backendVFinale.Models;

public class Superviseur
{
    public int SuperviseurId { get; set; }
    public string SecteurCode { get; set; } = null!;
    public string NomPrenom { get; set; } = null!;
    public string? Uap { get; set; }

    public Secteur SecteurNav { get; set; } = null!;
    public ICollection<Fabrication> Fabrications { get; set; } = [];
}
