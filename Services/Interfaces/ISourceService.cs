using backendVFinale.DTOs.Source;

namespace backendVFinale.Services.Interfaces;

public interface ISourceService
{
    Task<List<SourceDto>> GetAllAsync(bool includeArchived = false);
    Task<SourceDto?> GetByIdAsync(int id);
    Task<SourceDto> CreateAsync(CreateSourceDto dto);
    Task<SourceDto?> UpdateAsync(int id, UpdateSourceDto dto);
    Task<bool> DeleteAsync(int id);
    Task<bool> ArchiveAsync(int id);
}
