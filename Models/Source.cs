namespace backendVFinale.Models;

public class Source
{
    public int SourceId { get; set; }
    public string Name { get; set; } = null!;
    public string? Propos { get; set; }
    public string? Path { get; set; }
    public string? Description { get; set; }
    public bool Archived { get; set; }
    public int? SiteId { get; set; }
    public string? SecteurCode { get; set; }
    public string? ActiviteCode { get; set; }

    public ICollection<Credential> Credentials { get; set; } = [];
}
