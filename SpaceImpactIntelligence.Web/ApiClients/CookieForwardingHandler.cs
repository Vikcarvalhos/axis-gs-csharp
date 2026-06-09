using Microsoft.AspNetCore.Http;

namespace SpaceImpactIntelligence.Web.ApiClients;

/// <summary>
/// A <see cref="DelegatingHandler"/> that forwards the current user's cookies from the
/// incoming Web request to the outbound ApiService request, so server-side API calls carry
/// the authenticated session established with the API.
/// </summary>
public class CookieForwardingHandler : DelegatingHandler
{
    private readonly IHttpContextAccessor _httpContextAccessor;

    public CookieForwardingHandler(IHttpContextAccessor httpContextAccessor)
    {
        _httpContextAccessor = httpContextAccessor;
    }

    protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        var cookieHeader = _httpContextAccessor.HttpContext?.Request.Headers.Cookie.ToString();

        if (!string.IsNullOrEmpty(cookieHeader) && !request.Headers.Contains("Cookie"))
        {
            request.Headers.TryAddWithoutValidation("Cookie", cookieHeader);
        }

        return base.SendAsync(request, cancellationToken);
    }
}
