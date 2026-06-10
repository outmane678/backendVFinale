namespace backendVFinale.Models;

public class Secteur
{
    public string SecteurCode { get; set; } = null!;
    public string SecteurLibelle { get; set; } = null!;
    public string ActiviteCode { get; set; } = null!;

    public Activite Activite { get; set; } = null!;
    public ICollection<Pdc> Pdcs { get; set; } = [];
    public ICollection<Gamme> Gammes { get; set; } = [];
    public ICollection<Superviseur> Superviseurs { get; set; } = [];
    public ICollection<Fabrication> Fabrications { get; set; } = [];
}
