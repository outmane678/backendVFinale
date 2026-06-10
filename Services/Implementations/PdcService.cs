using backendVFinale.DTOs.Pdc;
using backendVFinale.Mappers;
using backendVFinale.Repositories.Interfaces;
using backendVFinale.Services.Interfaces;

namespace backendVFinale.Services.Implementations;

public class PdcService(IPdcRepository repository) : IPdcService
{
    public async Task<List<PdcDto>> GetAllAsync(string? secteur)
    {
        var items = await repository.GetAllAsync(secteur);
        return items.Select(PdcMapper.ToDto).ToList();
    }

    public async Task<PdcDto?> GetByIdAsync(int id)
    {
        var pdc = await repository.GetByIdAsync(id);
        return pdc is null ? null : PdcMapper.ToDto(pdc);
    }
}
