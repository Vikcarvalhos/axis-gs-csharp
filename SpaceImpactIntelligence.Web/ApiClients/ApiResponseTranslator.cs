using System.Net;
using System.Net.Http.Json;
using SpaceImpactIntelligence.Web.Models.Api;

namespace SpaceImpactIntelligence.Web.ApiClients;

/// <summary>
/// Shared helpers that translate HTTP responses into <see cref="ApiResult{T}"/> values,
/// mapping status codes to <see cref="ApiStatus"/> and parsing the API's error body
/// (message + offending fields) on failure.
/// </summary>
internal static class ApiResponseTranslator
{
    /// <summary>
    /// Translates a response that is expected to carry a JSON payload of <typeparamref name="T"/>
    /// on success. 200/201/204 → Success, 400 → ValidationError, 401/403/404 → respective statuses,
    /// anything else → TransportError.
    /// </summary>
    public static async Task<ApiResult<T>> TranslateAsync<T>(HttpResponseMessage response, CancellationToken cancellationToken)
    {
        switch (response.StatusCode)
        {
            case HttpStatusCode.OK:
            case HttpStatusCode.Created:
                var value = await ReadPayloadAsync<T>(response, cancellationToken).ConfigureAwait(false);
                return ApiResult<T>.Success(value);

            case HttpStatusCode.NoContent:
                return ApiResult<T>.Success(default);

            case HttpStatusCode.BadRequest:
                var error = await ReadErrorAsync(response, cancellationToken).ConfigureAwait(false);
                return ApiResult<T>.ValidationError(error?.Error, error?.Fields);

            case HttpStatusCode.Unauthorized:
                return ApiResult<T>.Unauthorized((await ReadErrorAsync(response, cancellationToken).ConfigureAwait(false))?.Error);

            case HttpStatusCode.Forbidden:
                return ApiResult<T>.Forbidden((await ReadErrorAsync(response, cancellationToken).ConfigureAwait(false))?.Error);

            case HttpStatusCode.NotFound:
                return ApiResult<T>.NotFound((await ReadErrorAsync(response, cancellationToken).ConfigureAwait(false))?.Error);

            default:
                return ApiResult<T>.TransportError($"The API returned an unexpected status code {(int)response.StatusCode}.");
        }
    }

    private static async Task<T?> ReadPayloadAsync<T>(HttpResponseMessage response, CancellationToken cancellationToken)
    {
        if (response.Content.Headers.ContentLength == 0)
        {
            return default;
        }

        try
        {
            return await response.Content.ReadFromJsonAsync<T>(cancellationToken).ConfigureAwait(false);
        }
        catch (Exception ex) when (ex is HttpRequestException or System.Text.Json.JsonException or NotSupportedException)
        {
            return default;
        }
    }

    private static async Task<ApiErrorResponse?> ReadErrorAsync(HttpResponseMessage response, CancellationToken cancellationToken)
    {
        try
        {
            return await response.Content.ReadFromJsonAsync<ApiErrorResponse>(cancellationToken).ConfigureAwait(false);
        }
        catch (Exception ex) when (ex is HttpRequestException or System.Text.Json.JsonException or NotSupportedException)
        {
            return null;
        }
    }
}
