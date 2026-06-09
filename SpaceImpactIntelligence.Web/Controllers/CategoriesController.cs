using Microsoft.AspNetCore.Mvc;
using SpaceImpactIntelligence.Web.ApiClients;
using SpaceImpactIntelligence.Web.Models;
using SpaceImpactIntelligence.Web.Models.Api;

namespace SpaceImpactIntelligence.Web.Controllers;

/// <summary>
/// Renders the Categories management pages (List, Create, Edit, Delete) by delegating
/// all data access to <see cref="CategoryApiClient"/> over HTTP.
///
/// Authorization model: the global authorization filter already requires an
/// authenticated session, so the List/Details views are available to every signed-in
/// user (Administrator and Researcher). The modify actions (Create/Edit/Delete) are
/// additionally gated server-side to Administrators; Researcher sessions never see the
/// controls in the UI and are blocked here as a defense-in-depth measure.
///
/// Error handling: every API call returns an <see cref="ApiResult{T}"/> whose non-success
/// status is translated into a user-facing indication — validation errors redisplay the
/// form with field messages, not-found surfaces a not-found message, and any other failure
/// surfaces a generic error via TempData on redirect.
/// </summary>
public class CategoriesController : Controller
{
    private const string AdministratorRole = "Administrator";

    private readonly CategoryApiClient _categoryApiClient;

    public CategoriesController(CategoryApiClient categoryApiClient)
    {
        _categoryApiClient = categoryApiClient;
    }

    private bool IsAdministrator => User.IsInRole(AdministratorRole);

    /// <summary>GET /Categories — lists all impact categories for any authenticated user.</summary>
    [HttpGet]
    public async Task<IActionResult> Index(CancellationToken cancellationToken)
    {
        var result = await _categoryApiClient.GetAllAsync(cancellationToken).ConfigureAwait(false);

        if (!result.IsSuccess)
        {
            TempData["ErrorMessage"] = result.ErrorMessage ?? "Unable to load categories.";
            return View(Array.Empty<CategoryDto>());
        }

        return View(result.Value ?? Array.Empty<CategoryDto>() as IReadOnlyList<CategoryDto>);
    }

    /// <summary>GET /Categories/Create — renders the create form (Administrators only).</summary>
    [HttpGet]
    public IActionResult Create()
    {
        if (!IsAdministrator)
        {
            return Forbidden();
        }

        return View(new CategoryFormViewModel());
    }

    /// <summary>POST /Categories/Create — creates a category via the API (Administrators only).</summary>
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(CategoryFormViewModel model, CancellationToken cancellationToken)
    {
        if (!IsAdministrator)
        {
            return Forbidden();
        }

        if (!ModelState.IsValid)
        {
            return View(model);
        }

        var result = await _categoryApiClient
            .CreateAsync(new CreateCategoryDto(model.Name, model.Description), cancellationToken)
            .ConfigureAwait(false);

        if (result.IsSuccess)
        {
            TempData["SuccessMessage"] = "Category created.";
            return RedirectToAction(nameof(Index));
        }

        return HandleWriteFailure(result, model);
    }

    /// <summary>GET /Categories/Edit/{id} — renders the edit form (Administrators only).</summary>
    [HttpGet]
    public async Task<IActionResult> Edit(int id, CancellationToken cancellationToken)
    {
        if (!IsAdministrator)
        {
            return Forbidden();
        }

        var result = await _categoryApiClient.GetByIdAsync(id, cancellationToken).ConfigureAwait(false);

        if (result.Status == ApiStatus.NotFound)
        {
            return NotFoundView(result.ErrorMessage);
        }

        if (!result.IsSuccess || result.Value is null)
        {
            TempData["ErrorMessage"] = result.ErrorMessage ?? "Unable to load the category.";
            return RedirectToAction(nameof(Index));
        }

        var category = result.Value;
        return View(new CategoryFormViewModel
        {
            Id = category.Id,
            Name = category.Name,
            Description = category.Description
        });
    }

    /// <summary>POST /Categories/Edit/{id} — updates a category via the API (Administrators only).</summary>
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, CategoryFormViewModel model, CancellationToken cancellationToken)
    {
        if (!IsAdministrator)
        {
            return Forbidden();
        }

        model.Id = id;

        if (!ModelState.IsValid)
        {
            return View(model);
        }

        var result = await _categoryApiClient
            .UpdateAsync(id, new CreateCategoryDto(model.Name, model.Description), cancellationToken)
            .ConfigureAwait(false);

        if (result.IsSuccess)
        {
            TempData["SuccessMessage"] = "Category updated.";
            return RedirectToAction(nameof(Index));
        }

        if (result.Status == ApiStatus.NotFound)
        {
            return NotFoundView(result.ErrorMessage);
        }

        return HandleWriteFailure(result, model);
    }

    /// <summary>GET /Categories/Delete/{id} — renders the delete confirmation (Administrators only).</summary>
    [HttpGet]
    public async Task<IActionResult> Delete(int id, CancellationToken cancellationToken)
    {
        if (!IsAdministrator)
        {
            return Forbidden();
        }

        var result = await _categoryApiClient.GetByIdAsync(id, cancellationToken).ConfigureAwait(false);

        if (result.Status == ApiStatus.NotFound)
        {
            return NotFoundView(result.ErrorMessage);
        }

        if (!result.IsSuccess || result.Value is null)
        {
            TempData["ErrorMessage"] = result.ErrorMessage ?? "Unable to load the category.";
            return RedirectToAction(nameof(Index));
        }

        return View(result.Value);
    }

    /// <summary>POST /Categories/Delete/{id} — deletes a category via the API (Administrators only).</summary>
    [HttpPost]
    [ActionName(nameof(Delete))]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(int id, CancellationToken cancellationToken)
    {
        if (!IsAdministrator)
        {
            return Forbidden();
        }

        var result = await _categoryApiClient.DeleteAsync(id, cancellationToken).ConfigureAwait(false);

        if (result.IsSuccess)
        {
            TempData["SuccessMessage"] = "Category deleted.";
            return RedirectToAction(nameof(Index));
        }

        if (result.Status == ApiStatus.NotFound)
        {
            return NotFoundView(result.ErrorMessage);
        }

        TempData["ErrorMessage"] = result.ErrorMessage ?? "Unable to delete the category.";
        return RedirectToAction(nameof(Index));
    }

    /// <summary>
    /// Translates a failed create/update <see cref="ApiResult{T}"/> into a redisplayed form:
    /// validation failures map field/general errors into ModelState; other failures surface a
    /// general model error.
    /// </summary>
    private IActionResult HandleWriteFailure(ApiResult<CategoryDto> result, CategoryFormViewModel model)
    {
        if (result.Status == ApiStatus.ValidationError)
        {
            if (result.FieldErrors.Count > 0)
            {
                foreach (var field in result.FieldErrors)
                {
                    ModelState.AddModelError(field, $"{field} is invalid.");
                }
            }

            ModelState.AddModelError(string.Empty, result.ErrorMessage ?? "The submitted data is invalid.");
        }
        else
        {
            ModelState.AddModelError(string.Empty, result.ErrorMessage ?? "Unable to save the category.");
        }

        return View(model);
    }

    /// <summary>Renders the shared not-found indication with a contextual message.</summary>
    private IActionResult NotFoundView(string? message)
    {
        Response.StatusCode = StatusCodes.Status404NotFound;
        ViewData["NotFoundMessage"] = message ?? "The requested category was not found.";
        return View("NotFound");
    }

    /// <summary>Renders the shared forbidden indication for Researcher attempts to reach modify actions.</summary>
    private IActionResult Forbidden()
    {
        Response.StatusCode = StatusCodes.Status403Forbidden;
        return View("Forbidden");
    }
}
