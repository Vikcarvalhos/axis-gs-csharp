using SpaceImpactIntelligence.Web.Models.Api;

namespace SpaceImpactIntelligence.Web.ApiClients;

/// <summary>
/// Typed client for dashboard statistics. The aggregate statistics are exposed by the
/// ApiService at GET /api/technologies/stats.
/// </summary>
public class StatisticsApiClient
{
    private readonly HttpClient _httpClient;

    public StatisticsApiClient(HttpClient httpClient)
    {
        _httpClient = httpClient;
    }

    public async Task<ApiResult<StatisticsDto>> GetStatisticsAsync(CancellationToken cancellationToken = default)
    {
        try
        {
            using var response = await _httpClient.GetAsync("/api/technologies/stats", cancellationToken).ConfigureAwait(false);
            return await ApiResponseTranslator.TranslateAsync<StatisticsDto>(response, cancellationToken).ConfigureAwait(false);
        }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException)
        {
            return ApiResult<StatisticsDto>.TransportError(ex.Message);
        }
    }
}
