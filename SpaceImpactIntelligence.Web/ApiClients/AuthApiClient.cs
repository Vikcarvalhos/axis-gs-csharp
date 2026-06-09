using System.Net;
using System.Net.Http.Json;
using SpaceImpactIntelligence.Web.Models.Api;

namespace SpaceImpactIntelligence.Web.ApiClients;

/// <summary>
/// Outcome of a login attempt. On success it carries the authenticated role and the
/// raw Set-Cookie header values returned by the API so the Web can forward/establish
/// the session cookie. On failure it carries only a generic indicator.
/// </summary>
public sealed class LoginResult
{
    public bool Succeeded { get; }

    /// <summary>The authenticated user's role (e.g. Administrator / Researcher); null on failure.</summary>
    public string? Role { get; }

    /// <summary>Raw Set-Cookie header values returned by the API on success; empty otherwise.</summary>
    public IReadOnlyList<string> SetCookieHeaders { get; }

    /// <summary>True when the failure was a transport/unexpected error rather than invalid credentials.</summary>
    public bool IsTransportError { get; }

    private LoginResult(bool succeeded, string? role, IReadOnlyList<string>? setCookieHeaders, bool isTransportError)
    {
        Succeeded = succeeded;
        Role = role;
        SetCookieHeaders = setCookieHeaders ?? Array.Empty<string>();
        IsTransportError = isTransportError;
    }

    public static LoginResult Success(string? role, IReadOnlyList<string> setCookieHeaders) =>
        new(true, role, setCookieHeaders, false);

    public static LoginResult Failure() => new(false, null, null, false);

    public static LoginResult TransportFailure() => new(false, null, null, true);
}

/// <summary>
/// Typed client for the /api/auth endpoints. Login returns enough to distinguish success
/// from a generic failure and captures the Set-Cookie header(s) from the API response so the
/// session cookie can be forwarded/established.
/// </summary>
public class AuthApiClient
{
    private readonly HttpClient _httpClient;

    public AuthApiClient(HttpClient httpClient)
    {
        _httpClient = httpClient;
    }

    public async Task<LoginResult> LoginAsync(LoginDto request, CancellationToken cancellationToken = default)
    {
        try
        {
            using var response = await _httpClient.PostAsJsonAsync("/api/auth/login", request, cancellationToken).ConfigureAwait(false);

            if (response.StatusCode == HttpStatusCode.OK)
            {
                string? role = null;
                try
                {
                    var body = await response.Content.ReadFromJsonAsync<LoginResponse>(cancellationToken).ConfigureAwait(false);
                    role = body?.Role;
                }
                catch (Exception ex) when (ex is HttpRequestException or System.Text.Json.JsonException or NotSupportedException)
                {
                // Body was unreadable; the login still succeeded so continue without a role.
                }

                var cookies = response.Headers.TryGetValues("Set-Cookie", out var values)
                    ? values.ToArray()
                    : Array.Empty<string>();

                return LoginResult.Success(role, cookies);
            }

            // 401 (and any other non-success) is treated as a generic invalid-credentials failure
            // without disclosing which credential was wrong.
            return LoginResult.Failure();
        }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException)
        {
            return LoginResult.TransportFailure();
        }
    }

    public async Task<ApiResult<bool>> LogoutAsync(CancellationToken cancellationToken = default)
    {
        try
        {
            using var response = await _httpClient.PostAsync("/api/auth/logout", content: null, cancellationToken).ConfigureAwait(false);
            var result = await ApiResponseTranslator.TranslateAsync<bool>(response, cancellationToken).ConfigureAwait(false);
            return result.IsSuccess ? ApiResult<bool>.Success(true) : result;
        }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException)
        {
            return ApiResult<bool>.TransportError(ex.Message);
        }
    }
}
