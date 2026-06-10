using backendVFinale.DTOs.Credential;
using backendVFinale.Mappers;
using backendVFinale.Repositories.Interfaces;
using backendVFinale.Services.Interfaces;

namespace backendVFinale.Services.Implementations;

public class CredentialService(ICredentialRepository repository, ISourceRepository sourceRepository) : ICredentialService
{
    public async Task<List<CredentialDto>> GetAllAsync()
    {
        var credentials = await repository.GetAllAsync();
        return credentials.Select(CredentialMapper.ToDto).ToList();
    }

    public async Task<List<CredentialDto>> GetBySourceIdAsync(int sourceId)
    {
        var credentials = await repository.GetBySourceIdAsync(sourceId);
        return credentials.Select(CredentialMapper.ToDto).ToList();
    }

    public async Task<CredentialDto?> GetByIdAsync(int id)
    {
        var credential = await repository.GetByIdAsync(id);
        return credential is null ? null : CredentialMapper.ToDto(credential);
    }

    public async Task<CredentialDto> CreateAsync(CreateCredentialDto dto)
    {
        if (!await sourceRepository.ExistsAsync(dto.SourceId))
            throw new ArgumentException($"Source {dto.SourceId} introuvable.");

        var entity = CredentialMapper.ToEntity(dto);
        var created = await repository.CreateAsync(entity);
        return CredentialMapper.ToDto(created);
    }

    public async Task<CredentialDto?> UpdateAsync(int id, UpdateCredentialDto dto)
    {
        var entity = await repository.GetByIdAsync(id);
        if (entity is null) return null;

        if (dto.SourceId.HasValue && !await sourceRepository.ExistsAsync(dto.SourceId.Value))
            throw new ArgumentException($"Source {dto.SourceId} introuvable.");

        CredentialMapper.ApplyUpdate(entity, dto);
        await repository.UpdateAsync(entity);

        var updated = await repository.GetByIdAsync(id);
        return CredentialMapper.ToDto(updated!);
    }

    public async Task<bool> DeleteAsync(int id) =>
        await repository.DeleteAsync(id);
}
