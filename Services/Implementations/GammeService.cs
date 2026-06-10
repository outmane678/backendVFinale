using backendVFinale.DTOs.Gamme;
using backendVFinale.Mappers;
using backendVFinale.Repositories.Interfaces;
using backendVFinale.Services.Interfaces;

namespace backendVFinale.Services.Implementations;

public class GammeService(IGammeRepository repository) : IGammeService
{
    public async Task<List<GammeDto>> GetAllAsync(string? secteur)
    {
        var items = await repository.GetAllAsync(secteur);
        return items.Select(GammeMapper.ToDto).ToList();
    }

    public async Task<GammeDto?> GetByIdAsync(int id)
    {
        var gamme = await repository.GetByIdAsync(id);
        return gamme is null ? null : GammeMapper.ToDto(gamme);
    }
}
