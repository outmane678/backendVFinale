using backendVFinale.DTOs.Credential;

namespace backendVFinale.Services.Interfaces;

public interface ICredentialService
{
    Task<List<CredentialDto>> GetAllAsync();
    Task<List<CredentialDto>> GetBySourceIdAsync(int sourceId);
    Task<CredentialDto?> GetByIdAsync(int id);
    Task<CredentialDto> CreateAsync(CreateCredentialDto dto);
    Task<CredentialDto?> UpdateAsync(int id, UpdateCredentialDto dto);
    Task<bool> DeleteAsync(int id);
}
