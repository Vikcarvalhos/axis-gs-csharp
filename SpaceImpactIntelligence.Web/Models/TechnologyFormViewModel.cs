using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.Rendering;
using SpaceImpactIntelligence.Web.Models.Api;

namespace SpaceImpactIntelligence.Web.Models;

/// <summary>
/// Backing model for the Technologies Create/Edit forms. Carries the editable
/// <see cref="CreateTechnologyDto"/> fields plus a category <see cref="SelectList"/>
/// for the dropdown. The category options are repopulated whenever the form is
/// (re)rendered, including after a validation failure.
/// </summary>
public class TechnologyFormViewModel
{
    /// <summary>Present on Edit (the technology being updated); null on Create.</summary>
    public int? Id { get; set; }

    [Required(ErrorMessage = "Name is required.")]
    [StringLength(200, ErrorMessage = "Name must be at most 200 characters.")]
    [Display(Name = "Name")]
    public string Name { get; set; } = string.Empty;

    [StringLength(1000, ErrorMessage = "Description must be at most 1000 characters.")]
    [Display(Name = "Description")]
    public string? Description { get; set; }

    [StringLength(200, ErrorMessage = "Space mission must be at most 200 characters.")]
    [Display(Name = "Space Mission")]
    public string? SpaceMission { get; set; }

    [Required(ErrorMessage = "Creation year is required.")]
    [Range(1957, 9999, ErrorMessage = "Creation year must be 1957 or later.")]
    [Display(Name = "Creation Year")]
    public int CreationYear { get; set; }

    [Required(ErrorMessage = "Category is required.")]
    [Range(1, int.MaxValue, ErrorMessage = "A category must be selected.")]
    [Display(Name = "Category")]
    public int CategoryId { get; set; }

    /// <summary>Options for the category dropdown; not bound from the form post.</summary>
    public IEnumerable<SelectListItem> CategoryOptions { get; set; } = Enumerable.Empty<SelectListItem>();

    /// <summary>Maps the form values onto the API request DTO.</summary>
    public CreateTechnologyDto ToCreateDto() =>
        new(Name, Description, SpaceMission, CreationYear, CategoryId);
}
