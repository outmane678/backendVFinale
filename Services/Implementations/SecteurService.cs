using backendVFinale.DTOs.Secteur;
using backendVFinale.Mappers;
using backendVFinale.Repositories.Interfaces;
using backendVFinale.Services.Interfaces;

namespace backendVFinale.Services.Implementations;

public class SecteurService(ISecteurRepository repository) : ISecteurService
{
    public async Task<List<SecteurDto>> GetAllAsync()
    {
        var secteurs = await repository.GetAllAsync();
        var result   = new List<SecteurDto>();
        foreach (var s in secteurs)
        {
            var nbOf = await repository.CountFabricationsAsync(s.SecteurCode);
            result.Add(SecteurMapper.ToDto(s, nbOf));
        }
        return result;
    }

    public async Task<SecteurDetailDto?> GetByCodeAsync(string code)
    {
        var secteur = await repository.GetByCodeAsync(code);
        if (secteur is null) return null;

        var nbOf  = await repository.CountFabricationsAsync(code);
        var nbPdc = await repository.CountPdcAsync(code);
        var nbGam = await repository.CountGammesAsync(code);
        var nbSup = await repository.CountSuperviseursAsync(code);

        return SecteurMapper.ToDetailDto(secteur, nbOf, nbPdc, nbGam, nbSup);
    }
}
