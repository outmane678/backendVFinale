using backendVFinale.DTOs;

namespace backendVFinale.Services.Interfaces;

public interface IDataDictionaryService
{
    Task<List<DataDictionaryDto>> GetAllAsync();
    Task<DataDictionaryDto?> GetByIdAsync(int id);
    Task<DataDictionaryDto> CreateAsync(CreateDataDictionaryDto dto);
    Task<DataDictionaryDto?> UpdateAsync(int id, UpdateDataDictionaryDto dto);
    Task<bool> ActivateAsync(int id);
    Task<bool> DeactivateAsync(int id);
}
