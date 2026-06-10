using backendVFinale.DTOs.Pdc;

namespace backendVFinale.Services.Interfaces;

public interface IPdcService
{
    Task<List<PdcDto>> GetAllAsync(string? secteur);
    Task<PdcDto?> GetByIdAsync(int id);
}
