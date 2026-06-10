using backendVFinale.Data;
using backendVFinale.Models;
using backendVFinale.Repositories.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace backendVFinale.Repositories.Implementations;

public class PdcRepository(GmdDbContext db) : IPdcRepository
{
    public async Task<List<Pdc>> GetAllAsync(string? secteur)
    {
        var query = db.Pdcs.AsQueryable();
        if (!string.IsNullOrEmpty(secteur))
            query = query.Where(p => p.SecteurCode == secteur);
        return await query.OrderBy(p => p.SecteurCode).ThenBy(p => p.PdcProd).ToListAsync();
    }

    public async Task<Pdc?> GetByIdAsync(int id) => await db.Pdcs.FindAsync(id);
}
