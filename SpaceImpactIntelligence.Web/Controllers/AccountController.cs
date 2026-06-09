using System.Security.Claims;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SpaceImpactIntelligence.Web.ApiClients;
using SpaceImpactIntelligence.Web.Models;
using SpaceImpactIntelligence.Web.Models.Api;

namespace SpaceImpactIntelligence.Web.Controllers;

/// <summary>
/// Handles browser authentication for the MVC app: rendering the Login page,
/// processing credential submissions through the ApiService, and ending the session
/// on logout. The Web maintains its OWN cookie session (separate from the API's);
/// after the API validates credentials, this controller signs the user in here with
/// a role claim so role-based UI and cookie-forwarded API calls both work.
///
/// NOTE: [AllowAnonymous] is applied to the Login GET/POST actions only (not the
/// whole controller) so the global AuthorizeFilter still protects Logout, keeping it
/// an authenticated-only action.
/// </summary>
public class AccountController : Controller
{
    private readonly AuthApiClient _authApiClient;

    public AccountController(AuthApiClient authApiClient)
    {
        _authApiClient = authApiClient;
    }

    /// <summary>GET /Account/Login — renders the login form, carrying an optional return URL.</summary>
    [HttpGet]
    [AllowAnonymous]
    public IActionResult Login(string? returnUrl = null)
    {
        // If already authenticated, send the user straight to the dashboard.
        if (User.Identity?.IsAuthenticated == true)
        {
            return RedirectToLocalOrDashboard(returnUrl);
        }

        return View(new LoginViewModel { ReturnUrl = returnUrl });
    }

    /// <summary>
    /// POST /Account/Login — validates credentials via the ApiService. On success,
    /// establishes the Web's authenticated session (with Name + Role claims) and
    /// navigates to the dashboard (or a safe local return URL). On failure, re-renders
    /// the form with a generic error and no session.
    /// </summary>
    [HttpPost]
    [AllowAnonymous]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Login(LoginViewModel model, CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid)
        {
            model.ErrorMessage = "Invalid credentials";
            model.Password = string.Empty;
            return View(model);
        }

        var result = await _authApiClient
            .LoginAsync(new LoginDto(model.Email, model.Password), cancellationToken)
            .ConfigureAwait(false);

        if (!result.Succeeded)
        {
            // Generic, non-specific error for both invalid credentials and transport
            // errors; never disclose which field was wrong.
            model.ErrorMessage = result.IsTransportError
                ? "Unable to sign in right now. Please try again."
                : "Invalid credentials";
            model.Password = string.Empty;
            return View(model);
        }

        // Build the Web session principal carrying the email (Name) and role claims so
        // User.IsInRole(...) drives role-based UI and the session cookie is established.
        var claims = new List<Claim>
        {
            new(ClaimTypes.Name, model.Email)
        };

        if (!string.IsNullOrWhiteSpace(result.Role))
        {
            claims.Add(new Claim(ClaimTypes.Role, result.Role));
        }

        var identity = new ClaimsIdentity(claims, CookieAuthenticationDefaults.AuthenticationScheme);
        var principal = new ClaimsPrincipal(identity);

        await HttpContext.SignInAsync(
            CookieAuthenticationDefaults.AuthenticationScheme,
            principal,
            new AuthenticationProperties { IsPersistent = false }).ConfigureAwait(false);

        return RedirectToLocalOrDashboard(model.ReturnUrl);
    }

    /// <summary>
    /// POST /Account/Logout — best-effort API logout then ends the Web session and
    /// redirects to the Login page.
    /// </summary>
    [HttpPost]
    [Authorize]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Logout(CancellationToken cancellationToken)
    {
        // Best-effort: ignore the API result so a transport hiccup never traps the
        // user in an authenticated state on the Web.
        await _authApiClient.LogoutAsync(cancellationToken).ConfigureAwait(false);

        await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme).ConfigureAwait(false);

        return RedirectToAction(nameof(Login));
    }

    /// <summary>
    /// Redirects to a safe local return URL when present, otherwise to the dashboard
    /// (Home/Index at "/"). Guards against open-redirect attacks.
    /// </summary>
    private IActionResult RedirectToLocalOrDashboard(string? returnUrl)
    {
        if (!string.IsNullOrEmpty(returnUrl) && Url.IsLocalUrl(returnUrl))
        {
            return Redirect(returnUrl);
        }

        return RedirectToAction("Index", "Home");
    }
}
