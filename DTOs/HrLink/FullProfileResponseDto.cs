namespace backendVFinale.DTOs.HrLink;

public class FullProfileResponseDto
{
    public int UserID { get; set; }
    public string? FirstName { get; set; }
    public string? LastName { get; set; }
    public string? Matricule { get; set; }
    public string? Avatar { get; set; }
    public string? Email { get; set; }
    public string? PhonePro { get; set; }
    public string? Gender { get; set; }
    public bool? Archive { get; set; }
}
