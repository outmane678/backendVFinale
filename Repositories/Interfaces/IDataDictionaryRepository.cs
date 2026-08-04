using backendVFinale.Models;

namespace backendVFinale.Repositories.Interfaces;

public interface IDataDictionaryRepository
{
    Task<List<DataDictionary>> GetAllAsync();
    Task<DataDictionary?> GetByIdAsync(int id);
    Task<DataDictionary> CreateAsync(DataDictionary entity);
    Task UpdateAsync(DataDictionary entity);
    Task<bool> ActivateAsync(int id);
    Task<bool> DeactivateAsync(int id);
    Task<bool> ExistsAsync(int id);
}
