using System.Net.Http.Json;
using SpaceImpactIntelligence.Web.Models.Api;

namespace SpaceImpactIntelligence.Web.ApiClients;

/// <summary>
/// Typed client for the /api/technologies resource area. Wraps the injected
/// <see cref="HttpClient"/> (resolved against the discovered ApiService endpoint with
/// cookie forwarding) and translates responses into <see cref="ApiResult{T}"/>.
/// </summary>
public class TechnologyApiClient
{
    private readonly HttpClient _httpClient;

    public TechnologyApiClient(HttpClient httpClient)
    {
        _httpClient = httpClient;
    }

    public async Task<ApiResult<IReadOnlyList<TechnologyDto>>> GetAllAsync(CancellationToken cancellationToken = default)
    {
        try
        {
            using var response = await _httpClient.GetAsync("/api/technologies", cancellationToken).ConfigureAwait(false);
            return await ApiResponseTranslator.TranslateAsync<IReadOnlyList<TechnologyDto>>(response, cancellationToken).ConfigureAwait(false);
        }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException)
        {
            return ApiResult<IReadOnlyList<TechnologyDto>>.TransportError(ex.Message);
        }
    }

    public async Task<ApiResult<TechnologyDto>> GetByIdAsync(int id, CancellationToken cancellationToken = default)
    {
        try
        {
            using var response = await _httpClient.GetAsync($"/api/technologies/{id}", cancellationToken).ConfigureAwait(false);
            return await ApiResponseTranslator.TranslateAsync<TechnologyDto>(response, cancellationToken).ConfigureAwait(false);
        }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException)
        {
            return ApiResult<TechnologyDto>.TransportError(ex.Message);
        }
    }

    public async Task<ApiResult<StatisticsDto>> GetStatsAsync(CancellationToken cancellationToken = default)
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

    public async Task<ApiResult<ImpactAnalysisDto>> GetImpactAnalysisAsync(int id, CancellationToken cancellationToken = default)
    {
        try
        {
            using var response = await _httpClient.GetAsync($"/api/technologies/{id}/impact-analysis", cancellationToken).ConfigureAwait(false);
            return await ApiResponseTranslator.TranslateAsync<ImpactAnalysisDto>(response, cancellationToken).ConfigureAwait(false);
        }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException)
        {
            return ApiResult<ImpactAnalysisDto>.TransportError(ex.Message);
        }
    }

    public async Task<ApiResult<TechnologyDto>> CreateAsync(CreateTechnologyDto request, CancellationToken cancellationToken = default)
    {
        try
        {
            using var response = await _httpClient.PostAsJsonAsync("/api/technologies", request, cancellationToken).ConfigureAwait(false);
            return await ApiResponseTranslator.TranslateAsync<TechnologyDto>(response, cancellationToken).ConfigureAwait(false);
        }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException)
        {
            return ApiResult<TechnologyDto>.TransportError(ex.Message);
        }
    }

    public async Task<ApiResult<TechnologyDto>> UpdateAsync(int id, CreateTechnologyDto request, CancellationToken cancellationToken = default)
    {
        try
        {
            using var response = await _httpClient.PutAsJsonAsync($"/api/technologies/{id}", request, cancellationToken).ConfigureAwait(false);
            return await ApiResponseTranslator.TranslateAsync<TechnologyDto>(response, cancellationToken).ConfigureAwait(false);
        }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException)
        {
            return ApiResult<TechnologyDto>.TransportError(ex.Message);
        }
    }

    public async Task<ApiResult<bool>> DeleteAsync(int id, CancellationToken cancellationToken = default)
    {
        try
        {
            using var response = await _httpClient.DeleteAsync($"/api/technologies/{id}", cancellationToken).ConfigureAwait(false);
            var result = await ApiResponseTranslator.TranslateAsync<bool>(response, cancellationToken).ConfigureAwait(false);
            return result.IsSuccess ? ApiResult<bool>.Success(true) : result;
        }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException)
        {
            return ApiResult<bool>.TransportError(ex.Message);
        }
    }
}
