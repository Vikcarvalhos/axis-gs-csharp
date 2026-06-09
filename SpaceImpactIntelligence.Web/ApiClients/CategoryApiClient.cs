using System.Net.Http.Json;
using SpaceImpactIntelligence.Web.Models.Api;

namespace SpaceImpactIntelligence.Web.ApiClients;

/// <summary>
/// Typed client for the /api/categories resource area.
/// </summary>
public class CategoryApiClient
{
    private readonly HttpClient _httpClient;

    public CategoryApiClient(HttpClient httpClient)
    {
        _httpClient = httpClient;
    }

    public async Task<ApiResult<IReadOnlyList<CategoryDto>>> GetAllAsync(CancellationToken cancellationToken = default)
    {
        try
        {
            using var response = await _httpClient.GetAsync("/api/categories", cancellationToken).ConfigureAwait(false);
            return await ApiResponseTranslator.TranslateAsync<IReadOnlyList<CategoryDto>>(response, cancellationToken).ConfigureAwait(false);
        }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException)
        {
            return ApiResult<IReadOnlyList<CategoryDto>>.TransportError(ex.Message);
        }
    }

    public async Task<ApiResult<CategoryDto>> GetByIdAsync(int id, CancellationToken cancellationToken = default)
    {
        try
        {
            using var response = await _httpClient.GetAsync($"/api/categories/{id}", cancellationToken).ConfigureAwait(false);
            return await ApiResponseTranslator.TranslateAsync<CategoryDto>(response, cancellationToken).ConfigureAwait(false);
        }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException)
        {
            return ApiResult<CategoryDto>.TransportError(ex.Message);
        }
    }

    public async Task<ApiResult<CategoryDto>> CreateAsync(CreateCategoryDto request, CancellationToken cancellationToken = default)
    {
        try
        {
            using var response = await _httpClient.PostAsJsonAsync("/api/categories", request, cancellationToken).ConfigureAwait(false);
            return await ApiResponseTranslator.TranslateAsync<CategoryDto>(response, cancellationToken).ConfigureAwait(false);
        }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException)
        {
            return ApiResult<CategoryDto>.TransportError(ex.Message);
        }
    }

    public async Task<ApiResult<CategoryDto>> UpdateAsync(int id, CreateCategoryDto request, CancellationToken cancellationToken = default)
    {
        try
        {
            using var response = await _httpClient.PutAsJsonAsync($"/api/categories/{id}", request, cancellationToken).ConfigureAwait(false);
            return await ApiResponseTranslator.TranslateAsync<CategoryDto>(response, cancellationToken).ConfigureAwait(false);
        }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException)
        {
            return ApiResult<CategoryDto>.TransportError(ex.Message);
        }
    }

    public async Task<ApiResult<bool>> DeleteAsync(int id, CancellationToken cancellationToken = default)
    {
        try
        {
            using var response = await _httpClient.DeleteAsync($"/api/categories/{id}", cancellationToken).ConfigureAwait(false);
            var result = await ApiResponseTranslator.TranslateAsync<bool>(response, cancellationToken).ConfigureAwait(false);
            return result.IsSuccess ? ApiResult<bool>.Success(true) : result;
        }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException)
        {
            return ApiResult<bool>.TransportError(ex.Message);
        }
    }
}
