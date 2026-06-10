using backendVFinale.DTOs.Fabrication;
using backendVFinale.Mappers;
using backendVFinale.Models;
using backendVFinale.Repositories.Interfaces;
using backendVFinale.Services.Interfaces;

namespace backendVFinale.Services.Implementations;

public class FabricationService(IFabricationRepository repository) : IFabricationService
{
    public async Task<FabricationListResponseDto> GetAllAsync(FabricationFilterDto filter)
    {
        var (items, total) = await repository.GetFilteredAsync(filter);
        var dtos = items.Select(FabricationMapper.ToListDto).ToList();
        return FabricationMapper.ToListResponse(dtos, total, filter);
    }

    public async Task<Fabrication?> GetByIdAsync(int id) =>
        await repository.GetByIdAsync(id);

    public async Task<List<FabricationStatsDto>> GetStatsAsync(string? secteur, string? activite) =>
        await repository.GetStatsAsync(secteur, activite);
}
