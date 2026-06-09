using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using SpaceImpactIntelligence.Web.ApiClients;
using SpaceImpactIntelligence.Web.Models;
using SpaceImpactIntelligence.Web.Models.Api;

namespace SpaceImpactIntelligence.Web.Controllers;

/// <summary>
/// Browser-facing pages for managing technologies. All actions require an
/// authenticated session (enforced by the global authorization filter). The list
/// and details pages are available to every authenticated user; the create/edit/
/// delete controls are only rendered for Administrators in the views,
/// and the API itself rejects unauthorized mutations (defense in depth).
///
/// Every API call returns an <see cref="ApiResult{T}"/> whose non-success statuses
/// are translated into user-facing error indications: a TempData error message on
/// redirect, an inline alert on a rendered page, or field errors redisplayed on the
/// form.
/// </summary>
public class TechnologiesController : Controller
{
    private readonly TechnologyApiClient _technologyApiClient;
    private readonly CategoryApiClient _categoryApiClient;

    public TechnologiesController(TechnologyApiClient technologyApiClient, CategoryApiClient categoryApiClient)
    {
        _technologyApiClient = technologyApiClient;
        _categoryApiClient = categoryApiClient;
    }

    /// <summary>GET /Technologies — responsive list of all technologies.</summary>
    [HttpGet]
    public async Task<IActionResult> Index(CancellationToken cancellationToken)
    {
        var result = await _technologyApiClient.GetAllAsync(cancellationToken).ConfigureAwait(false);

        if (!result.IsSuccess)
        {
            ViewBag.ErrorMessage = result.ErrorMessage ?? "Unable to load technologies.";
            return View(Array.Empty<TechnologyDto>());
        }

        // Resolve category names for display; tolerate a category lookup failure by
        // falling back to showing the raw CategoryId.
        ViewBag.CategoryNames = await BuildCategoryNameMapAsync(cancellationToken).ConfigureAwait(false);
        return View(result.Value ?? Array.Empty<TechnologyDto>() as IReadOnlyList<TechnologyDto>);
    }

    /// <summary>GET /Technologies/Details/{id} — read-only view of a single technology.</summary>
    [HttpGet]
    public async Task<IActionResult> Details(int id, CancellationToken cancellationToken)
    {
        var result = await _technologyApiClient.GetByIdAsync(id, cancellationToken).ConfigureAwait(false);

        if (!result.IsSuccess || result.Value is null)
        {
            TempData["ErrorMessage"] = result.Status == ApiStatus.NotFound
                ? "The requested technology was not found."
                : result.ErrorMessage ?? "Unable to load the technology.";
            return RedirectToAction(nameof(Index));
        }

        ViewBag.CategoryName = await ResolveCategoryNameAsync(result.Value.CategoryId, cancellationToken).ConfigureAwait(false);
        return View(result.Value);
    }

    /// <summary>GET /Technologies/Create — renders an empty create form with the category dropdown.</summary>
    [HttpGet]
    public async Task<IActionResult> Create(CancellationToken cancellationToken)
    {
        var model = new TechnologyFormViewModel
        {
            CreationYear = DateTime.UtcNow.Year
        };
        model.CategoryOptions = await BuildCategoryOptionsAsync(model.CategoryId, cancellationToken).ConfigureAwait(false);
        return View(model);
    }

    /// <summary>POST /Technologies/Create — creates a technology, redisplaying the form on validation failure.</summary>
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(TechnologyFormViewModel model, CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid)
        {
            model.CategoryOptions = await BuildCategoryOptionsAsync(model.CategoryId, cancellationToken).ConfigureAwait(false);
            return View(model);
        }

        var result = await _technologyApiClient.CreateAsync(model.ToCreateDto(), cancellationToken).ConfigureAwait(false);

        if (result.IsSuccess && result.Value is not null)
        {
            TempData["SuccessMessage"] = "Technology created successfully.";
            return RedirectToAction(nameof(Details), new { id = result.Value.Id });
        }

        ApplyApiErrors(result, model);
        model.CategoryOptions = await BuildCategoryOptionsAsync(model.CategoryId, cancellationToken).ConfigureAwait(false);
        return View(model);
    }

    /// <summary>GET /Technologies/Edit/{id} — loads the technology into the edit form.</summary>
    [HttpGet]
    public async Task<IActionResult> Edit(int id, CancellationToken cancellationToken)
    {
        var result = await _technologyApiClient.GetByIdAsync(id, cancellationToken).ConfigureAwait(false);

        if (!result.IsSuccess || result.Value is null)
        {
            TempData["ErrorMessage"] = result.Status == ApiStatus.NotFound
                ? "The requested technology was not found."
                : result.ErrorMessage ?? "Unable to load the technology.";
            return RedirectToAction(nameof(Index));
        }

        var dto = result.Value;
        var model = new TechnologyFormViewModel
        {
            Id = dto.Id,
            Name = dto.Name,
            Description = dto.Description,
            SpaceMission = dto.SpaceMission,
            CreationYear = dto.CreationYear,
            CategoryId = dto.CategoryId
        };
        model.CategoryOptions = await BuildCategoryOptionsAsync(model.CategoryId, cancellationToken).ConfigureAwait(false);
        return View(model);
    }

    /// <summary>POST /Technologies/Edit/{id} — updates a technology, redisplaying the form on validation failure.</summary>
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, TechnologyFormViewModel model, CancellationToken cancellationToken)
    {
        model.Id = id;

        if (!ModelState.IsValid)
        {
            model.CategoryOptions = await BuildCategoryOptionsAsync(model.CategoryId, cancellationToken).ConfigureAwait(false);
            return View(model);
        }

        var result = await _technologyApiClient.UpdateAsync(id, model.ToCreateDto(), cancellationToken).ConfigureAwait(false);

        if (result.IsSuccess && result.Value is not null)
        {
            TempData["SuccessMessage"] = "Technology updated successfully.";
            return RedirectToAction(nameof(Details), new { id = result.Value.Id });
        }

        if (result.Status == ApiStatus.NotFound)
        {
            TempData["ErrorMessage"] = "The requested technology was not found.";
            return RedirectToAction(nameof(Index));
        }

        ApplyApiErrors(result, model);
        model.CategoryOptions = await BuildCategoryOptionsAsync(model.CategoryId, cancellationToken).ConfigureAwait(false);
        return View(model);
    }

    /// <summary>GET /Technologies/Delete/{id} — renders the delete confirmation page.</summary>
    [HttpGet]
    public async Task<IActionResult> Delete(int id, CancellationToken cancellationToken)
    {
        var result = await _technologyApiClient.GetByIdAsync(id, cancellationToken).ConfigureAwait(false);

        if (!result.IsSuccess || result.Value is null)
        {
            TempData["ErrorMessage"] = result.Status == ApiStatus.NotFound
                ? "The requested technology was not found."
                : result.ErrorMessage ?? "Unable to load the technology.";
            return RedirectToAction(nameof(Index));
        }

        ViewBag.CategoryName = await ResolveCategoryNameAsync(result.Value.CategoryId, cancellationToken).ConfigureAwait(false);
        return View(result.Value);
    }

    /// <summary>POST /Technologies/Delete/{id} — confirms and performs the deletion.</summary>
    [HttpPost]
    [ActionName("Delete")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(int id, CancellationToken cancellationToken)
    {
        var result = await _technologyApiClient.DeleteAsync(id, cancellationToken).ConfigureAwait(false);

        if (result.IsSuccess)
        {
            TempData["SuccessMessage"] = "Technology deleted successfully.";
            return RedirectToAction(nameof(Index));
        }

        TempData["ErrorMessage"] = result.Status == ApiStatus.NotFound
            ? "The requested technology was not found."
            : result.ErrorMessage ?? "Unable to delete the technology.";
        return RedirectToAction(nameof(Index));
    }

    /// <summary>
    /// Surfaces API validation/transport errors on the form. Field-level errors are
    /// attached to ModelState so they render next to the inputs; a general message is
    /// added for non-field errors.
    /// </summary>
    private void ApplyApiErrors<T>(ApiResult<T> result, TechnologyFormViewModel model)
    {
        if (result.Status == ApiStatus.ValidationError && result.FieldErrors.Count > 0)
        {
            foreach (var field in result.FieldErrors)
            {
                ModelState.AddModelError(field, $"{field} is invalid.");
            }
        }

        ModelState.AddModelError(string.Empty, result.ErrorMessage ?? "Unable to save the technology.");
    }

    /// <summary>Builds the category dropdown options, selecting the supplied category.</summary>
    private async Task<IEnumerable<SelectListItem>> BuildCategoryOptionsAsync(int selectedId, CancellationToken cancellationToken)
    {
        var result = await _categoryApiClient.GetAllAsync(cancellationToken).ConfigureAwait(false);

        if (!result.IsSuccess || result.Value is null)
        {
            // Surface the inability to load categories without throwing; the form still
            // renders with an empty dropdown and a general error.
            ModelState.AddModelError(string.Empty, "Unable to load categories. Please try again.");
            return Enumerable.Empty<SelectListItem>();
        }

        return result.Value
            .Select(c => new SelectListItem
            {
                Value = c.Id.ToString(),
                Text = c.Name,
                Selected = c.Id == selectedId
            })
            .ToList();
    }

    /// <summary>Builds a CategoryId-to-Name map for display; empty on lookup failure.</summary>
    private async Task<IReadOnlyDictionary<int, string>> BuildCategoryNameMapAsync(CancellationToken cancellationToken)
    {
        var result = await _categoryApiClient.GetAllAsync(cancellationToken).ConfigureAwait(false);

        if (!result.IsSuccess || result.Value is null)
        {
            return new Dictionary<int, string>();
        }

        return result.Value.ToDictionary(c => c.Id, c => c.Name);
    }

    /// <summary>Resolves a single category name for display; null on lookup failure.</summary>
    private async Task<string?> ResolveCategoryNameAsync(int categoryId, CancellationToken cancellationToken)
    {
        var result = await _categoryApiClient.GetByIdAsync(categoryId, cancellationToken).ConfigureAwait(false);
        return result.IsSuccess ? result.Value?.Name : null;
    }
}
