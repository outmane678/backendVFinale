using backendVFinale.Models;

namespace backendVFinale.Repositories.Interfaces;

public interface ISourceRepository
{
    Task<List<Source>> GetAllAsync(bool includeArchived = false);
    Task<Source?> GetByIdAsync(int id);
    Task<Source> CreateAsync(Source source);
    Task UpdateAsync(Source source);
    Task<bool> DeleteAsync(int id);
    Task<bool> ArchiveAsync(int id);
    Task<bool> ExistsAsync(int id);
}
