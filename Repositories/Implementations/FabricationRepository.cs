using backendVFinale.Data;
using backendVFinale.DTOs.Fabrication;
using backendVFinale.Mappers;
using backendVFinale.Models;
using backendVFinale.Repositories.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace backendVFinale.Repositories.Implementations;

public class FabricationRepository(GmdDbContext db) : IFabricationRepository
{
    public async Task<(List<Fabrication> Items, int Total)> GetFilteredAsync(FabricationFilterDto filter)
    {
        var query = db.Fabrications
            .Include(f => f.PdcNav)
            .Include(f => f.GammeNav)
            .Include(f => f.SuperviseurNav)
            .Include(f => f.SecteurNav)
            .AsQueryable();

        if (!string.IsNullOrEmpty(filter.Secteur))
            query = query.Where(f => f.SecteurCode == filter.Secteur);

        if (!string.IsNullOrEmpty(filter.Activite))
            query = query.Where(f => f.SecteurNav.ActiviteCode == filter.Activite);

        if (filter.DateFrom.HasValue)
            query = query.Where(f => f.DateCpt >= filter.DateFrom.Value);

        if (filter.DateTo.HasValue)
            query = query.Where(f => f.DateCpt <= filter.DateTo.Value);

        var total = await query.CountAsync();
        var items = await query
            .OrderByDescending(f => f.DateCpt)
            .ThenBy(f => f.FabricationId)
            .Skip((filter.Page - 1) * filter.PageSize)
            .Take(filter.PageSize)
            .ToListAsync();

        return (items, total);
    }

    public async Task<Fabrication?> GetByIdAsync(int id) =>
        await db.Fabrications
            .Include(f => f.References)
            .Include(f => f.Rebuts)
            .Include(f => f.Mods)
            .FirstOrDefaultAsync(f => f.FabricationId == id);

    public async Task<List<FabricationStatsDto>> GetStatsAsync(string? secteur, string? activite)
    {
        var query = db.Fabrications.AsQueryable();

        if (!string.IsNullOrEmpty(secteur))
            query = query.Where(f => f.SecteurCode == secteur);

        if (!string.IsNullOrEmpty(activite))
            query = query.Where(f => f.SecteurNav.ActiviteCode == activite);

        return await query
            .GroupBy(f => f.SecteurCode)
            .Select(g => FabricationMapper.ToStatsDto(
                g.Key,
                g.Count(),
                g.Sum(f => f.Tfonct),
                g.Sum(f => f.Tdnet),
                g.Average(f => f.NbOperateur)))
            .ToListAsync();
    }
}
