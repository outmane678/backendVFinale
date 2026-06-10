using backendVFinale.DTOs.Import;
using backendVFinale.Mappers;
using backendVFinale.Repositories.Interfaces;
using backendVFinale.Services.Interfaces;

namespace backendVFinale.Services.Implementations;

public class ImportLogService(IImportLogRepository repository) : IImportLogService
{
    public async Task<ImportHistoryResponseDto> GetHistoryAsync(int limit)
    {
        var logs = await repository.GetHistoryAsync(limit);
        return new ImportHistoryResponseDto
        {
            Total = logs.Count,
            Logs  = logs.Select(ImportMapper.ToLogDto).ToList(),
        };
    }
}
