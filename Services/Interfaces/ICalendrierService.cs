using backendVFinale.DTOs.Calendrier;

namespace backendVFinale.Services.Interfaces;

public interface ICalendrierService
{
    Task<List<CalendrierDto>> GetFilteredAsync(CalendrierFilterDto filter);
}
