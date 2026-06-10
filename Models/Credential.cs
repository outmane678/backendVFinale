namespace backendVFinale.Models;

public class Credential
{
    public int Id { get; set; }
    public string User { get; set; } = null!;
    public string Password { get; set; } = null!;
    public int SourceId { get; set; }
    public string? Type { get; set; }

    public Source Source { get; set; } = null!;
}
