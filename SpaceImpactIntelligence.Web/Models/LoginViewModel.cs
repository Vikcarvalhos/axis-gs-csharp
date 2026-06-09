using System.ComponentModel.DataAnnotations;

namespace SpaceImpactIntelligence.Web.Models;

/// <summary>
/// Backs the Login page form. Carries the submitted credentials, an optional safe
/// local return URL to honor after a successful sign-in, and a generic
/// error message rendered when authentication fails.
/// </summary>
public class LoginViewModel
{
    [Required]
    [EmailAddress]
    [Display(Name = "Email")]
    public string Email { get; set; } = string.Empty;

    [Required]
    [DataType(DataType.Password)]
    [Display(Name = "Password")]
    public string Password { get; set; } = string.Empty;

    /// <summary>Optional URL to redirect to after login; only honored when local.</summary>
    public string? ReturnUrl { get; set; }

    /// <summary>Generic error message shown when login fails; intentionally non-specific.</summary>
    public string? ErrorMessage { get; set; }
}
