namespace backendVFinale.DTOs.Import;

public class ImportStatusDto
{
    public bool     Running       { get; set; }
    public string   Status        { get; set; } = null!;
    public string?  CurrentSector { get; set; }
    public string?  CurrentTable  { get; set; }
    public int      SectorsTotal  { get; set; }
    public int      SectorsDone   { get; set; }
    public int      TotalRows     { get; set; }
    public DateTime? StartedAt   { get; set; }
    public DateTime? FinishedAt  { get; set; }
    public string?  LastError    { get; set; }
}

public class ImportLogDto
{
    public int      Id               { get; set; }
    public DateTime StartedAt        { get; set; }
    public DateTime? FinishedAt      { get; set; }
    public int      DurationMs       { get; set; }
    public string   DurationFormatted { get; set; } = null!;
    public string   Status           { get; set; } = null!;
    public int      SectorsProcessed  { get; set; }
    public int      TotalRowsInserted { get; set; }
    public string?  Trigger          { get; set; }
    public string?  Details          { get; set; }
    public string?  ErrorMessage     { get; set; }
}

public class ImportHistoryResponseDto
{
    public int               Total { get; set; }
    public List<ImportLogDto> Logs { get; set; } = [];
}

public class ImportNextRunDto
{
    public bool      Enabled  { get; set; }
    public string?   Message  { get; set; }
    public DateTime? NextRun  { get; set; }
    public double?   InHours  { get; set; }
    public string?   Folder   { get; set; }
}
