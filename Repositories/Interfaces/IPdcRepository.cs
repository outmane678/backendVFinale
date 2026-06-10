using backendVFinale.Models;

namespace backendVFinale.Repositories.Interfaces;

public interface IPdcRepository
{
    Task<List<Pdc>> GetAllAsync(string? secteur);
    Task<Pdc?> GetByIdAsync(int id);
}
