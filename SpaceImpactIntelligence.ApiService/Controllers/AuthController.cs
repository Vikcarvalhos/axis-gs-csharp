using System.Security.Claims;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SpaceImpactIntelligence.ApiService.DTOs;
using IAuthenticationService = SpaceImpactIntelligence.ApiService.Interfaces.IAuthenticationService;

namespace SpaceImpactIntelligence.ApiService.Controllers;

/// <summary>
/// Handles cookie-based authentication: login (issue cookie) and logout (clear cookie).
/// </summary>
[ApiController]
[Route("api/auth")]
public class AuthController : ControllerBase
{
    private readonly IAuthenticationService _authenticationService;

    public AuthController(IAuthenticationService authenticationService)
    {
        _authenticationService = authenticationService;
    }

    /// <summary>
    /// Authenticates a user by email/password and issues an authentication cookie on success.
    /// On failure, returns a generic 401 that does not reveal whether the email or password was
    /// wrong.
    /// </summary>
    [HttpPost("login")]
    [AllowAnonymous]
    public async Task<IActionResult> Login([FromBody] LoginDto loginDto)
    {
        var result = await _authenticationService.AuthenticateAsync(loginDto.Email, loginDto.Password);

        if (!result.Success)
        {
            // Generic message — must not disclose which credential was incorrect.
            return Unauthorized(new { message = "Invalid credentials." });
        }

        var identity = new ClaimsIdentity(result.Claims, CookieAuthenticationDefaults.AuthenticationScheme);
        var principal = new ClaimsPrincipal(identity);

        await HttpContext.SignInAsync(
            CookieAuthenticationDefaults.AuthenticationScheme,
            principal,
            new AuthenticationProperties
            {
                IsPersistent = true,
                IssuedUtc = result.IssuedUtc,
                ExpiresUtc = result.ExpiresUtc
            });

        // Minimal body — never include the password hash or other sensitive data.
        return Ok(new { role = result.Role });
    }

    /// <summary>
    /// Clears the authentication cookie for the current authenticated user.
    /// </summary>
    [HttpPost("logout")]
    [Authorize]
    public async Task<IActionResult> Logout()
    {
        await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
        return Ok();
    }
}
