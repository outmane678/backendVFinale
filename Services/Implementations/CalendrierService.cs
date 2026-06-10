using backendVFinale.DTOs.Calendrier;
using backendVFinale.Mappers;
using backendVFinale.Repositories.Interfaces;
using backendVFinale.Services.Interfaces;

namespace backendVFinale.Services.Implementations;

public class CalendrierService(ICalendrierRepository repository) : ICalendrierService
{
    public async Task<List<CalendrierDto>> GetFilteredAsync(CalendrierFilterDto filter)
    {
        var items = await repository.GetFilteredAsync(filter);
        return items.Select(CalendrierMapper.ToDto).ToList();
    }
}
