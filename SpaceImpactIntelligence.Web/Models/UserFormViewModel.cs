using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace SpaceImpactIntelligence.Web.Models;

/// <summary>
/// Backs the Users Create and Edit forms. Mirrors the API's valid-user-data rules
///: Name 1–200 non-whitespace chars, well-formed Email ≤ 256 chars,
/// Role of Administrator or Researcher, password 8–128 chars. Field-level
/// <see cref="ApiClients.ApiResult{T}.FieldErrors"/> returned by the API are merged
/// into ModelState so the form redisplays with per-field messages.
/// </summary>
public class UserFormViewModel
{
    /// <summary>Identifier of the user being edited; null/0 when creating.</summary>
    public int Id { get; set; }

    [Required]
    [StringLength(200, MinimumLength = 1)]
    [Display(Name = "Name")]
    public string Name { get; set; } = string.Empty;

    [Required]
    [EmailAddress]
    [StringLength(256)]
    [Display(Name = "Email")]
    public string Email { get; set; } = string.Empty;

    [Required]
    [Display(Name = "Role")]
    public string Role { get; set; } = string.Empty;

    [Required]
    [StringLength(128, MinimumLength = 8)]
    [DataType(DataType.Password)]
    [Display(Name = "Password")]
    public string Password { get; set; } = string.Empty;

    /// <summary>True when editing an existing user; drives titles and button labels.</summary>
    public bool IsEdit => Id > 0;

    /// <summary>The supported roles rendered as a dropdown.</summary>
    public IEnumerable<SelectListItem> RoleOptions { get; } = new[]
    {
        new SelectListItem("Administrator", "Administrator"),
        new SelectListItem("Researcher", "Researcher")
    };
}
