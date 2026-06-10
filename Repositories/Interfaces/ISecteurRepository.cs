using backendVFinale.Models;

namespace backendVFinale.Repositories.Interfaces;

public interface ISecteurRepository
{
    Task<List<Secteur>> GetAllAsync();
    Task<Secteur?> GetByCodeAsync(string code);
    Task<int> CountFabricationsAsync(string secteurCode);
    Task<int> CountPdcAsync(string secteurCode);
    Task<int> CountGammesAsync(string secteurCode);
    Task<int> CountSuperviseursAsync(string secteurCode);
}
