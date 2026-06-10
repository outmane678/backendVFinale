using backendVFinale.DTOs.Import;
using backendVFinale.Models;
using backendVFinale.Services;

namespace backendVFinale.Mappers;

public static class ImportMapper
{
    public static ImportStatusDto ToStatusDto(ImportState state) => new()
    {
        Running       = state.Running,
        Status        = state.Status,
        CurrentSector = state.CurrentSector,
        CurrentTable  = state.CurrentTable,
        SectorsTotal  = state.SectorsTotal,
        SectorsDone   = state.SectorsDone,
        TotalRows     = state.TotalRows,
        StartedAt     = state.StartedAt,
        FinishedAt    = state.FinishedAt,
        LastError     = state.LastError,
    };

    public static ImportLogDto ToLogDto(ImportLog l) => new()
    {
        Id               = l.Id,
        StartedAt        = l.StartedAt,
        FinishedAt       = l.FinishedAt,
        DurationMs       = l.DurationMs,
        DurationFormatted = l.DurationMs < 60000
            ? $"{l.DurationMs / 1000}s"
            : $"{l.DurationMs / 60000}m {(l.DurationMs % 60000) / 1000}s",
        Status           = l.Status ?? "unknown",
        SectorsProcessed  = l.SectorsProcessed,
        TotalRowsInserted = l.TotalRowsInserted,
        Trigger          = l.Trigger,
        Details          = l.Details,
        ErrorMessage     = l.ErrorMessage,
    };
}
