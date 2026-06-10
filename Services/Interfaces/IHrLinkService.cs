using backendVFinale.DTOs.HrLink;

namespace backendVFinale.Services.Interfaces;

public interface IHrLinkService
{
    /// <summary>Gets minimal profile information for all employees (for dropdowns / user pickers).</summary>
    Task<List<ShortProfileResponseDto>?> GetProfilesMinimalAsync();

    /// <summary>Gets detailed profile information for a specific user by their User ID.</summary>
    Task<FullProfileResponseDto?> GetProfileByUserIdAsync(int userId);

    /// <summary>Gets all sites from HrLink.</summary>
    Task<List<SiteDto>?> GetSitesAsync();
}
