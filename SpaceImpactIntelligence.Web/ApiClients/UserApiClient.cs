using System.Net.Http.Json;
using SpaceImpactIntelligence.Web.Models.Api;

namespace SpaceImpactIntelligence.Web.ApiClients;

/// <summary>
/// Typed client for the /api/users resource area.
/// </summary>
public class UserApiClient
{
    private readonly HttpClient _httpClient;

    public UserApiClient(HttpClient httpClient)
    {
        _httpClient = httpClient;
    }

    public async Task<ApiResult<IReadOnlyList<UserDto>>> GetAllAsync(CancellationToken cancellationToken = default)
    {
        try
        {
            using var response = await _httpClient.GetAsync("/api/users", cancellationToken).ConfigureAwait(false);
            return await ApiResponseTranslator.TranslateAsync<IReadOnlyList<UserDto>>(response, cancellationToken).ConfigureAwait(false);
        }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException)
        {
            return ApiResult<IReadOnlyList<UserDto>>.TransportError(ex.Message);
        }
    }

    public async Task<ApiResult<UserDto>> GetByIdAsync(int id, CancellationToken cancellationToken = default)
    {
        try
        {
            using var response = await _httpClient.GetAsync($"/api/users/{id}", cancellationToken).ConfigureAwait(false);
            return await ApiResponseTranslator.TranslateAsync<UserDto>(response, cancellationToken).ConfigureAwait(false);
        }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException)
        {
            return ApiResult<UserDto>.TransportError(ex.Message);
        }
    }

    public async Task<ApiResult<UserDto>> CreateAsync(CreateUserDto request, CancellationToken cancellationToken = default)
    {
        try
        {
            using var response = await _httpClient.PostAsJsonAsync("/api/users", request, cancellationToken).ConfigureAwait(false);
            return await ApiResponseTranslator.TranslateAsync<UserDto>(response, cancellationToken).ConfigureAwait(false);
        }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException)
        {
            return ApiResult<UserDto>.TransportError(ex.Message);
        }
    }

    public async Task<ApiResult<UserDto>> UpdateAsync(int id, CreateUserDto request, CancellationToken cancellationToken = default)
    {
        try
        {
            using var response = await _httpClient.PutAsJsonAsync($"/api/users/{id}", request, cancellationToken).ConfigureAwait(false);
            return await ApiResponseTranslator.TranslateAsync<UserDto>(response, cancellationToken).ConfigureAwait(false);
        }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException)
        {
            return ApiResult<UserDto>.TransportError(ex.Message);
        }
    }

    public async Task<ApiResult<bool>> DeleteAsync(int id, CancellationToken cancellationToken = default)
    {
        try
        {
            using var response = await _httpClient.DeleteAsync($"/api/users/{id}", cancellationToken).ConfigureAwait(false);
            var result = await ApiResponseTranslator.TranslateAsync<bool>(response, cancellationToken).ConfigureAwait(false);
            return result.IsSuccess ? ApiResult<bool>.Success(true) : result;
        }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException)
        {
            return ApiResult<bool>.TransportError(ex.Message);
        }
    }
}
