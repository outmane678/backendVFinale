using backendVFinale.Models;

namespace backendVFinale.Repositories.Interfaces;

public interface IGammeRepository
{
    Task<List<Gamme>> GetAllAsync(string? secteur);
    Task<Gamme?> GetByIdAsync(int id);
}
