using backendVFinale.DTOs.Analytics;

namespace backendVFinale.Services.Interfaces;

public interface IAnalyticsService
{
    Task<AnalyticsResponseDto> GetAnalyticsAsync(AnalyticsFilterDto filters);
}
