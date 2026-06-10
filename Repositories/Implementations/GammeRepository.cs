using backendVFinale.Data;
using backendVFinale.Models;
using backendVFinale.Repositories.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace backendVFinale.Repositories.Implementations;

public class GammeRepository(GmdDbContext db) : IGammeRepository
{
    public async Task<List<Gamme>> GetAllAsync(string? secteur)
    {
        var query = db.Gammes.AsQueryable();
        if (!string.IsNullOrEmpty(secteur))
            query = query.Where(g => g.SecteurCode == secteur);
        return await query.OrderBy(g => g.SecteurCode).ThenBy(g => g.IdGamme).ToListAsync();
    }

    public async Task<Gamme?> GetByIdAsync(int id) => await db.Gammes.FindAsync(id);
}
