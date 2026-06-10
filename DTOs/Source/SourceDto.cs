namespace backendVFinale.DTOs.Source;

public class SourceDto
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
    public int CredentialsCount { get; set; }
}

public class CreateSourceDto
{
    public string Name { get; set; } = null!;
    public string? Propos { get; set; }
    public string? Path { get; set; }
    public string? Description { get; set; }
    public bool Archived { get; set; }
    public int? SiteId { get; set; }
    public string? SecteurCode { get; set; }
    public string? ActiviteCode { get; set; }
}

public class UpdateSourceDto
{
    public string? Name { get; set; }
    public string? Propos { get; set; }
    public string? Path { get; set; }
    public string? Description { get; set; }
    public bool? Archived { get; set; }
    public int? SiteId { get; set; }
    public string? SecteurCode { get; set; }
    public string? ActiviteCode { get; set; }
}
