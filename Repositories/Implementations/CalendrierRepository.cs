using backendVFinale.Data;
using backendVFinale.DTOs.Calendrier;
using backendVFinale.Models;
using backendVFinale.Repositories.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace backendVFinale.Repositories.Implementations;

public class CalendrierRepository(GmdDbContext db) : ICalendrierRepository
{
    public async Task<List<Calendrier>> GetFilteredAsync(CalendrierFilterDto filter)
    {
        var query = db.Calendriers.AsQueryable();
        if (!string.IsNullOrEmpty(filter.Mois))
            query = query.Where(c => c.Mois == filter.Mois);
        if (!string.IsNullOrEmpty(filter.TypeJour))
            query = query.Where(c => c.TypeJour == filter.TypeJour);
        return await query.OrderBy(c => c.DateCalendrier).ToListAsync();
    }
}
