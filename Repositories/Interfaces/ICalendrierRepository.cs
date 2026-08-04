using backendVFinale.DTOs;
using backendVFinale.Models;

namespace backendVFinale.Repositories.Interfaces;

public interface ICalendrierRepository
{
    Task<List<Calendrier>> GetFilteredAsync(CalendrierFilterDto filter);
}
