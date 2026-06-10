using backendVFinale.Models;

namespace backendVFinale.Repositories.Interfaces;

public interface ICredentialRepository
{
    Task<List<Credential>> GetAllAsync();
    Task<List<Credential>> GetBySourceIdAsync(int sourceId);
    Task<Credential?> GetByIdAsync(int id);
    Task<Credential> CreateAsync(Credential credential);
    Task UpdateAsync(Credential credential);
    Task<bool> DeleteAsync(int id);
}
