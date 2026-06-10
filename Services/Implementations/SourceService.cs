using backendVFinale.DTOs.Source;
using backendVFinale.Mappers;
using backendVFinale.Repositories.Interfaces;
using backendVFinale.Services.Interfaces;

namespace backendVFinale.Services.Implementations;

public class SourceService(ISourceRepository repository) : ISourceService
{
    public async Task<List<SourceDto>> GetAllAsync(bool includeArchived = false)
    {
        var sources = await repository.GetAllAsync(includeArchived);
        return sources.Select(SourceMapper.ToDto).ToList();
    }

    public async Task<SourceDto?> GetByIdAsync(int id)
    {
        var source = await repository.GetByIdAsync(id);
        return source is null ? null : SourceMapper.ToDto(source);
    }

    public async Task<SourceDto> CreateAsync(CreateSourceDto dto)
    {
        var entity = SourceMapper.ToEntity(dto);
        var created = await repository.CreateAsync(entity);
        var full = await repository.GetByIdAsync(created.SourceId);
        return SourceMapper.ToDto(full!);
    }

    public async Task<SourceDto?> UpdateAsync(int id, UpdateSourceDto dto)
    {
        var entity = await repository.GetByIdAsync(id);
        if (entity is null) return null;

        SourceMapper.ApplyUpdate(entity, dto);
        await repository.UpdateAsync(entity);

        var updated = await repository.GetByIdAsync(id);
        return SourceMapper.ToDto(updated!);
    }

    public async Task<bool> DeleteAsync(int id) =>
        await repository.DeleteAsync(id);

    public async Task<bool> ArchiveAsync(int id) =>
        await repository.ArchiveAsync(id);
}
