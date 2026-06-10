using backendVFinale.DTOs.Import;

namespace backendVFinale.Services.Interfaces;

public interface IImportLogService
{
    Task<ImportHistoryResponseDto> GetHistoryAsync(int limit);
}
