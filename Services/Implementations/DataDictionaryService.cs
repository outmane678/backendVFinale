using backendVFinale.DTOs;
using backendVFinale.Mappers;
using backendVFinale.Repositories.Interfaces;
using backendVFinale.Services.Interfaces;

namespace backendVFinale.Services.Implementations;

public class DataDictionaryService(IDataDictionaryRepository repository) : IDataDictionaryService
{
    public async Task<List<DataDictionaryDto>> GetAllAsync()
    {
        var items = await repository.GetAllAsync();
        return items.Select(DataDictionaryMapper.ToDto).ToList();
    }

    public async Task<DataDictionaryDto?> GetByIdAsync(int id)
    {
        var item = await repository.GetByIdAsync(id);
        return item is null ? null : DataDictionaryMapper.ToDto(item);
    }

    public async Task<DataDictionaryDto> CreateAsync(CreateDataDictionaryDto dto)
    {
        var entity = DataDictionaryMapper.ToEntity(dto);
        var created = await repository.CreateAsync(entity);
        return DataDictionaryMapper.ToDto(created);
    }

    public async Task<DataDictionaryDto?> UpdateAsync(int id, UpdateDataDictionaryDto dto)
    {
        var entity = await repository.GetByIdAsync(id);
        if (entity is null) return null;

        DataDictionaryMapper.ApplyUpdate(entity, dto);
        await repository.UpdateAsync(entity);

        var updated = await repository.GetByIdAsync(id);
        return DataDictionaryMapper.ToDto(updated!);
    }

    public async Task<bool> ActivateAsync(int id) =>
        await repository.ActivateAsync(id);

    public async Task<bool> DeactivateAsync(int id) =>
        await repository.DeactivateAsync(id);
}
