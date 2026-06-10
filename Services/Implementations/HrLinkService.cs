using backendVFinale.DTOs.HrLink;
using backendVFinale.Services.Interfaces;
using System.Text.Json;

namespace backendVFinale.Services.Implementations;

public class HrLinkService : IHrLinkService
{
    private readonly IHttpClientFactory _httpClientFactory;
    private readonly ILogger<HrLinkService> _logger;
    private readonly string _baseUrl;
    private readonly string _token;
    private readonly string _getProfilesMinimalEndpoint;
    private readonly string _getProfileByUserIdEndpoint;
    private readonly string _getSitesEndpoint;

    public HrLinkService(
        IHttpClientFactory httpClientFactory,
        IConfiguration configuration,
        ILogger<HrLinkService> logger)
    {
        _httpClientFactory = httpClientFactory;
        _logger = logger;
        _baseUrl = configuration.GetValue<string>("ExternalApis:HrLink:BaseUrl") ?? "http://10.200.0.222:10800";
        _token = configuration.GetValue<string>("ExternalApis:HrLink:Token") ?? string.Empty;
        _getProfilesMinimalEndpoint = configuration.GetValue<string>("ExternalApis:HrLink:Endpoints:GetProfilesMinimal") ?? "/api/external/Profiles/minimal";
        _getProfileByUserIdEndpoint = configuration.GetValue<string>("ExternalApis:HrLink:Endpoints:GetProfileByUserId") ?? "/api/external/profiles/ByUserId/{UserId}";
        _getSitesEndpoint = configuration.GetValue<string>("ExternalApis:HrLink:Endpoints:GetSites") ?? "/api/External/sites/all";
    }

    /// <inheritdoc/>
    public async Task<List<ShortProfileResponseDto>?> GetProfilesMinimalAsync()
    {
        try
        {
            var url = $"{_baseUrl}{_getProfilesMinimalEndpoint}";
            _logger.LogInformation("Fetching minimal profiles from HrLink: {Url}", url);

            var httpClient = CreateAuthenticatedClient();
            var response = await httpClient.GetAsync(url);

            if (response.IsSuccessStatusCode)
            {
                var content = await response.Content.ReadAsStringAsync();
                return JsonSerializer.Deserialize<List<ShortProfileResponseDto>>(content, JsonOptions);
            }

            _logger.LogWarning("HrLink returned {StatusCode} for GetProfilesMinimal", response.StatusCode);
            return null;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error fetching minimal profiles from HrLink");
            return null;
        }
    }

    /// <inheritdoc/>
    public async Task<FullProfileResponseDto?> GetProfileByUserIdAsync(int userId)
    {
        try
        {
            var endpoint = _getProfileByUserIdEndpoint.Replace("{UserId}", userId.ToString());
            var url = $"{_baseUrl}{endpoint}";
            _logger.LogInformation("Fetching profile from HrLink for User ID {UserId}: {Url}", userId, url);

            var httpClient = CreateAuthenticatedClient();
            var response = await httpClient.GetAsync(url);

            if (response.IsSuccessStatusCode)
            {
                var content = await response.Content.ReadAsStringAsync();
                return JsonSerializer.Deserialize<FullProfileResponseDto>(content, JsonOptions);
            }

            _logger.LogWarning("HrLink returned {StatusCode} for GetProfileByUserId (User ID {UserId})",
                response.StatusCode, userId);
            return null;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error fetching profile from HrLink for User ID {UserId}", userId);
            return null;
        }
    }

    /// <inheritdoc/>
    public async Task<List<SiteDto>?> GetSitesAsync()
    {
        try
        {
            var url = $"{_baseUrl}{_getSitesEndpoint}";
            _logger.LogInformation("Fetching sites from HrLink: {Url}", url);

            var httpClient = CreateAuthenticatedClient();
            var response = await httpClient.GetAsync(url);

            if (response.IsSuccessStatusCode)
            {
                var content = await response.Content.ReadAsStringAsync();
                return JsonSerializer.Deserialize<List<SiteDto>>(content, JsonOptions);
            }

            _logger.LogWarning("HrLink returned {StatusCode} for GetSites", response.StatusCode);
            return null;
        }
        catch (Exception ex)
        {
            _logger.LogWarning("HrLink sites unreachable: {Message}", ex.Message);
            return null;
        }
    }

    // ── Helpers ──────────────────────────────────────────────────────────────

    private HttpClient CreateAuthenticatedClient()
    {
        var client = _httpClientFactory.CreateClient();
        client.Timeout = TimeSpan.FromSeconds(8);
        if (!string.IsNullOrWhiteSpace(_token))
        {
            client.DefaultRequestHeaders.Authorization =
                new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", _token);
        }
        return client;
    }

    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNameCaseInsensitive = true
    };
}
