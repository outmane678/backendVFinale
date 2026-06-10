namespace backendVFinale.Models;

public class ImportLog
{
    public int Id { get; set; }
    public DateTime StartedAt { get; set; }
    public DateTime? FinishedAt { get; set; }
    public int DurationMs { get; set; }
    public string Status { get; set; } = "running";
    public int SectorsProcessed { get; set; }
    public int TotalRowsInserted { get; set; }
    public string? Details { get; set; }
    public string? ErrorMessage { get; set; }
    public string Trigger { get; set; } = "scheduler";
}
