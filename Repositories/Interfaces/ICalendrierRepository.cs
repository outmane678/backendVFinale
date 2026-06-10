using backendVFinale.DTOs.Calendrier;
using backendVFinale.Models;

namespace backendVFinale.Repositories.Interfaces;

public interface ICalendrierRepository
{
    Task<List<Calendrier>> GetFilteredAsync(CalendrierFilterDto filter);
}
