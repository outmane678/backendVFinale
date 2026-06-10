using backendVFinale.Models;

namespace backendVFinale.Repositories.Interfaces;

public interface IImportLogRepository
{
    Task<List<ImportLog>> GetHistoryAsync(int limit);
}
