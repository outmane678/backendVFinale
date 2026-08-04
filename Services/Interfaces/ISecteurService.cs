using backendVFinale.DTOs;

namespace backendVFinale.Services.Interfaces;

public interface ISecteurService
{
    Task<List<SecteurDto>> GetAllAsync();
    Task<SecteurDetailDto?> GetByCodeAsync(string code);
}
