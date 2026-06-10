using backendVFinale.DTOs.Fabrication;
using backendVFinale.Models;

namespace backendVFinale.Repositories.Interfaces;

public interface IFabricationRepository
{
    Task<(List<Fabrication> Items, int Total)> GetFilteredAsync(FabricationFilterDto filter);
    Task<Fabrication?> GetByIdAsync(int id);
    Task<List<FabricationStatsDto>> GetStatsAsync(string? secteur, string? activite);
}
