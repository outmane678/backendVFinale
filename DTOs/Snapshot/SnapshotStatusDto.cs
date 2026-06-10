namespace backendVFinale.DTOs.Snapshot;

public class SnapshotStatusDto
{
    public string?   LastBuildAt { get; set; }
    public int       RowCount    { get; set; }
    public int       DurationMs  { get; set; }
    public string    Status      { get; set; } = "empty";
}

public class SnapshotRebuildResponseDto
{
    public bool   Success    { get; set; } = true;
    public string Status     { get; set; } = "ready";
    public int    RowCount   { get; set; }
    public long   DurationMs { get; set; }
}
