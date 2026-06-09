using System.Security.Claims;
using SpaceImpactIntelligence.ApiService.Interfaces;

namespace SpaceImpactIntelligence.ApiService.Services;

/// <summary>
/// Credential-verification service backed by BCrypt password hashing and the user repository.
/// Depends only on <see cref="IUserRepository"/> — never on AppDbContext.
/// Does not configure cookie middleware; it verifies credentials and produces an
/// <see cref="AuthenticationResult"/> the AuthController/cookie config consumes.
/// </summary>
public sealed class AuthenticationService : IAuthenticationService
{
    /// <summary>
    /// The authentication cookie lifetime: 30 minutes after issuance. Exposed as a named
    /// constant so the cookie configuration reference the
    /// single source of truth rather than re-declaring the duration.
    /// </summary>
    public static readonly TimeSpan CookieLifetime = TimeSpan.FromMinutes(30);

    private readonly IUserRepository _userRepository;

    public AuthenticationService(IUserRepository userRepository)
    {
        _userRepository = userRepository;
    }

    /// <inheritdoc />
    public string HashPassword(string password) => BCrypt.Net.BCrypt.HashPassword(password);

    /// <inheritdoc />
    public bool VerifyPassword(string password, string hash) => BCrypt.Net.BCrypt.Verify(password, hash);

    /// <inheritdoc />
    public async Task<AuthenticationResult> AuthenticateAsync(string email, string password)
    {
        var user = await _userRepository.GetByEmailAsync(email);

        // Single generic failure for both "user not found" and "password mismatch" so the two cases
        // are indistinguishable to the caller.
        if (user is null || !VerifyPassword(password, user.PasswordHash))
        {
            return AuthenticationResult.Failure;
        }

        var claims = new List<Claim>
        {
            new(ClaimTypes.NameIdentifier, user.Id.ToString()),
            new(ClaimTypes.Name, user.Name),
            new(ClaimTypes.Email, user.Email),
            new(ClaimTypes.Role, user.Role),
        };

        return AuthenticationResult.SuccessResult(user.Role, claims, DateTimeOffset.UtcNow);
    }
}
