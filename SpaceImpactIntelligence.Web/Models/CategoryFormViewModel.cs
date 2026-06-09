using System.ComponentModel.DataAnnotations;

namespace SpaceImpactIntelligence.Web.Models;

/// <summary>
/// Backing model for the Category create/edit forms. Carries the editable fields
/// plus the identifier used by the edit/delete flows. Field-level validation errors
/// returned by the ApiService are surfaced through <see cref="ModelStateDictionary"/>
/// when the controller redisplays the form.
/// </summary>
public class CategoryFormViewModel
{
    public int Id { get; set; }

    [Required(ErrorMessage = "Name is required.")]
    [StringLength(200, ErrorMessage = "Name must be at most 200 characters.")]
    [Display(Name = "Name")]
    public string Name { get; set; } = string.Empty;

    [StringLength(1000, ErrorMessage = "Description must be at most 1000 characters.")]
    [Display(Name = "Description")]
    public string? Description { get; set; }
}
