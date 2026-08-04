using backendVFinale.DTOs;

namespace backendVFinale.Services.Interfaces;

public interface IGammeService
{
    Task<List<GammeDto>> GetAllAsync(string? secteur);
    Task<GammeDto?> GetByIdAsync(int id);
}
