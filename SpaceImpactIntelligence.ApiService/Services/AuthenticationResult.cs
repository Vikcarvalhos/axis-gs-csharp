using System.Security.Claims;

namespace SpaceImpactIntelligence.ApiService.Services;

/// <summary>
/// Result of an authentication attempt produced by <see cref="IAuthenticationService"/>.
///
/// Design notes:
/// - On failure the result is a single, generic value (<see cref="Failure"/>). It deliberately
/// carries no detail that would reveal whether the email or the password was wrong.
/// - On success the result carries the user's <see cref="Role"/> and the <see cref="Claims"/>
/// that the AuthController/cookie configuration uses to build the auth cookie.
/// - The 30-minute cookie expiration is represented two ways so downstream code can use whichever
/// it needs: an absolute <see cref="ExpiresUtc"/> (issuance instant + 30 minutes) computed when
/// the success result is created, and the reusable <see cref="AuthenticationService.CookieLifetime"/>
/// constant (the 30-minute <see cref="TimeSpan"/>) referenced by the cookie config and tests.
/// </summary>
public sealed class AuthenticationResult
{
    private AuthenticationResult(
        bool success,
        string? role,
        IReadOnlyList<Claim> claims,
        DateTimeOffset? issuedUtc,
        DateTimeOffset? expiresUtc)
    {
        Success = success;
        Role = role;
        Claims = claims;
        IssuedUtc = issuedUtc;
        ExpiresUtc = expiresUtc;
    }

    /// <summary>True when the supplied credentials were valid.</summary>
    public bool Success { get; }

    /// <summary>The authenticated user's role (Administrator or Researcher); null on failure.</summary>
    public string? Role { get; }

    /// <summary>The claims to place on the authentication cookie; empty on failure.</summary>
    public IReadOnlyList<Claim> Claims { get; }

    /// <summary>The instant the result was issued; null on failure.</summary>
    public DateTimeOffset? IssuedUtc { get; }

    /// <summary>
    /// Absolute expiration of the authentication cookie, computed as <see cref="IssuedUtc"/> plus
    /// <see cref="AuthenticationService.CookieLifetime"/> (30 minutes). Null on failure.
    /// </summary>
    public DateTimeOffset? ExpiresUtc { get; }

    /// <summary>
    /// Builds a successful result carrying the role claim and a 30-minute expiration measured from
    /// <paramref name="issuedUtc"/>.
    /// </summary>
    public static AuthenticationResult SuccessResult(string role, IReadOnlyList<Claim> claims, DateTimeOffset issuedUtc) =>
        new(true, role, claims, issuedUtc, issuedUtc + AuthenticationService.CookieLifetime);

    /// <summary>
    /// The single generic failure value. Used for both "no such user" and "wrong password" so the
    /// two cases are indistinguishable to callers.
    /// </summary>
    public static AuthenticationResult Failure { get; } =
        new(false, null, Array.Empty<Claim>(), null, null);
}
