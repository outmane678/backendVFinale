namespace backendVFinale.Models;

public class Activite
{
    public string ActiviteCode { get; set; } = null!;
    public string ActiviteLibelle { get; set; } = null!;

    public ICollection<Secteur> Secteurs { get; set; } = [];
}
