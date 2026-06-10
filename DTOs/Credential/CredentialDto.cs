namespace backendVFinale.DTOs.Credential;

public class CredentialDto
{
    public int Id { get; set; }
    public string User { get; set; } = null!;
    public int SourceId { get; set; }
    public string? SourceName { get; set; }
    public string? Type { get; set; }
}

public class CreateCredentialDto
{
    public string User { get; set; } = null!;
    public string Password { get; set; } = null!;
    public int SourceId { get; set; }
    public string? Type { get; set; }
}

public class UpdateCredentialDto
{
    public string? User { get; set; }
    public string? Password { get; set; }
    public int? SourceId { get; set; }
    public string? Type { get; set; }
}
