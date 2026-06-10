using backendVFinale.DTOs.Fabrication;
using backendVFinale.Models;

namespace backendVFinale.Services.Interfaces;

public interface IFabricationService
{
    Task<FabricationListResponseDto> GetAllAsync(FabricationFilterDto filter);
    Task<Fabrication?> GetByIdAsync(int id);
    Task<List<FabricationStatsDto>> GetStatsAsync(string? secteur, string? activite);
}
