namespace backendVFinale.DTOs.HrLink;

public class SiteDto
{
    public int SiteId { get; set; }
    public string? Name { get; set; }
    public string? City { get; set; }
    public string? Country { get; set; }
    public string? Description { get; set; }
    public int? GroupId { get; set; }
    public string? GroupName { get; set; }
    public int? FieldId { get; set; }
    public string? FieldName { get; set; }
    public bool Archive { get; set; }
    public int? CreatedBy { get; set; }
    public string? CreatedByName { get; set; }
    public DateTime? CreatedAt { get; set; }
}
