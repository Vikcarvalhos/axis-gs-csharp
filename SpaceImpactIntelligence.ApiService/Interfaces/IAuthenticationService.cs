using SpaceImpactIntelligence.ApiService.Services;

namespace SpaceImpactIntelligence.ApiService.Interfaces;

/// <summary>
/// Verifies user credentials and produces the data needed to issue an authentication cookie.
/// Cookie middleware configuration is the responsibility of the auth wiring; this
/// service only verifies credentials and produces the result/claims.
/// </summary>
public interface IAuthenticationService
{
    /// <summary>
    /// Authenticates a user by email and password. Returns a successful result carrying the role
    /// claim and a 30-minute expiration on valid credentials, or a single generic failure (that does
    /// not reveal whether the email or password was wrong) on invalid credentials.
    /// </summary>
    Task<AuthenticationResult> AuthenticateAsync(string email, string password);

    /// <summary>Produces a BCrypt hash of the supplied plaintext password.</summary>
    string HashPassword(string password);

    /// <summary>Verifies a plaintext password against a stored BCrypt hash.</summary>
    bool VerifyPassword(string password, string hash);
}
