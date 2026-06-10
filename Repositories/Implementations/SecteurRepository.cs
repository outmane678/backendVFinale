using backendVFinale.Data;
using backendVFinale.Models;
using backendVFinale.Repositories.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace backendVFinale.Repositories.Implementations;

public class SecteurRepository(GmdDbContext db) : ISecteurRepository
{
    public async Task<List<Secteur>> GetAllAsync() =>
        await db.Secteurs.Include(s => s.Activite).ToListAsync();

    public async Task<Secteur?> GetByCodeAsync(string code) =>
        await db.Secteurs.Include(s => s.Activite).FirstOrDefaultAsync(s => s.SecteurCode == code);

    public async Task<int> CountFabricationsAsync(string code) =>
        await db.Fabrications.CountAsync(f => f.SecteurCode == code);

    public async Task<int> CountPdcAsync(string code) =>
        await db.Pdcs.CountAsync(p => p.SecteurCode == code);

    public async Task<int> CountGammesAsync(string code) =>
        await db.Gammes.CountAsync(g => g.SecteurCode == code);

    public async Task<int> CountSuperviseursAsync(string code) =>
        await db.Superviseurs.CountAsync(s => s.SecteurCode == code);
}
