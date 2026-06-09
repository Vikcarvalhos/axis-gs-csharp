using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SpaceImpactIntelligence.Web.ApiClients;
using SpaceImpactIntelligence.Web.Models;
using SpaceImpactIntelligence.Web.Models.Api;

namespace SpaceImpactIntelligence.Web.Controllers;

/// <summary>
/// Browser-facing CRUD for users. User management is an Administrator-only capability
///: the whole controller is gated with
/// <c>[Authorize(Roles = "Administrator")]</c> so Researchers (who don't even see the
/// Users nav link) cannot reach these pages, and the API independently enforces the
/// same role on /api/users. Every action translates non-success
/// <see cref="ApiResult{T}"/> outcomes into user-facing error indications via TempData
/// or ModelState. Views never render a password hash — only Name, Email, Role.
/// </summary>
[Authorize(Roles = "Administrator")]
public class UsersController : Controller
{
    private const string ErrorMessageKey = "ErrorMessage";
    private const string SuccessMessageKey = "SuccessMessage";

    private readonly UserApiClient _userApiClient;

    public UsersController(UserApiClient userApiClient)
    {
        _userApiClient = userApiClient;
    }

    /// <summary>GET /Users — responsive list of users (Name, Email, Role).</summary>
    [HttpGet]
    public async Task<IActionResult> Index(CancellationToken cancellationToken)
    {
        var result = await _userApiClient.GetAllAsync(cancellationToken).ConfigureAwait(false);

        if (!result.IsSuccess)
        {
            TempData[ErrorMessageKey] = DescribeError(result.Status, result.ErrorMessage);
            return View(Array.Empty<UserDto>());
        }

        return View(result.Value ?? Array.Empty<UserDto>() as IReadOnlyList<UserDto>);
    }

    /// <summary>GET /Users/Create — renders an empty user form.</summary>
    [HttpGet]
    public IActionResult Create()
    {
        return View(new UserFormViewModel());
    }

    /// <summary>
    /// POST /Users/Create — creates the user through the API. Validation errors are
    /// merged into ModelState and the form is redisplayed; other failures surface as a
    /// page-level alert.
    /// </summary>
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(UserFormViewModel model, CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid)
        {
            return View(model);
        }

        var request = new CreateUserDto(model.Name, model.Email, model.Role, model.Password);
        var result = await _userApiClient.CreateAsync(request, cancellationToken).ConfigureAwait(false);

        if (result.IsSuccess)
        {
            TempData[SuccessMessageKey] = "User created successfully.";
            return RedirectToAction(nameof(Index));
        }

        return HandleFormFailure(result.Status, result.ErrorMessage, result.FieldErrors, model);
    }

    /// <summary>GET /Users/Edit/{id} — loads the user and renders the edit form.</summary>
    [HttpGet]
    public async Task<IActionResult> Edit(int id, CancellationToken cancellationToken)
    {
        var result = await _userApiClient.GetByIdAsync(id, cancellationToken).ConfigureAwait(false);

        if (!result.IsSuccess || result.Value is null)
        {
            if (result.Status == ApiStatus.NotFound)
            {
                return NotFoundIndication();
            }

            TempData[ErrorMessageKey] = DescribeError(result.Status, result.ErrorMessage);
            return RedirectToAction(nameof(Index));
        }

        var user = result.Value;
        var model = new UserFormViewModel
        {
            Id = user.Id,
            Name = user.Name,
            Email = user.Email,
            Role = user.Role
        };

        return View(model);
    }

    /// <summary>
    /// POST /Users/Edit/{id} — updates the user through the API. Validation errors are
    /// merged into ModelState; not-found and other failures surface appropriately.
    /// </summary>
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, UserFormViewModel model, CancellationToken cancellationToken)
    {
        model.Id = id;

        if (!ModelState.IsValid)
        {
            return View(model);
        }

        var request = new CreateUserDto(model.Name, model.Email, model.Role, model.Password);
        var result = await _userApiClient.UpdateAsync(id, request, cancellationToken).ConfigureAwait(false);

        if (result.IsSuccess)
        {
            TempData[SuccessMessageKey] = "User updated successfully.";
            return RedirectToAction(nameof(Index));
        }

        if (result.Status == ApiStatus.NotFound)
        {
            return NotFoundIndication();
        }

        return HandleFormFailure(result.Status, result.ErrorMessage, result.FieldErrors, model);
    }

    /// <summary>GET /Users/Delete/{id} — renders a delete confirmation page.</summary>
    [HttpGet]
    public async Task<IActionResult> Delete(int id, CancellationToken cancellationToken)
    {
        var result = await _userApiClient.GetByIdAsync(id, cancellationToken).ConfigureAwait(false);

        if (!result.IsSuccess || result.Value is null)
        {
            if (result.Status == ApiStatus.NotFound)
            {
                return NotFoundIndication();
            }

            TempData[ErrorMessageKey] = DescribeError(result.Status, result.ErrorMessage);
            return RedirectToAction(nameof(Index));
        }

        return View(result.Value);
    }

    /// <summary>POST /Users/Delete/{id} — deletes the user through the API.</summary>
    [HttpPost]
    [ActionName("Delete")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(int id, CancellationToken cancellationToken)
    {
        var result = await _userApiClient.DeleteAsync(id, cancellationToken).ConfigureAwait(false);

        if (result.IsSuccess)
        {
            TempData[SuccessMessageKey] = "User deleted successfully.";
            return RedirectToAction(nameof(Index));
        }

        if (result.Status == ApiStatus.NotFound)
        {
            return NotFoundIndication();
        }

        TempData[ErrorMessageKey] = DescribeError(result.Status, result.ErrorMessage);
        return RedirectToAction(nameof(Index));
    }

    /// <summary>
    /// Merges API field errors into ModelState (so per-field messages render) and adds a
    /// summary-level message for non-validation failures, then redisplays the form.
    /// </summary>
    private IActionResult HandleFormFailure(
        ApiStatus status,
        string? errorMessage,
        IReadOnlyList<string> fieldErrors,
        UserFormViewModel model)
    {
        if (status == ApiStatus.ValidationError)
        {
            foreach (var field in fieldErrors)
            {
                ModelState.AddModelError(field, $"{field} is invalid.");
            }

            ModelState.AddModelError(string.Empty, errorMessage ?? "The submitted data is invalid.");
        }
        else
        {
            ModelState.AddModelError(string.Empty, DescribeError(status, errorMessage));
        }

        return View(model);
    }

    /// <summary>Renders a not-found indication for a missing user.</summary>
    private IActionResult NotFoundIndication()
    {
        TempData[ErrorMessageKey] = "The requested user was not found.";
        return RedirectToAction(nameof(Index));
    }

    /// <summary>Maps an API status into a concise, user-facing error indication.</summary>
    private static string DescribeError(ApiStatus status, string? errorMessage) => status switch
    {
        ApiStatus.NotFound => "The requested user was not found.",
        ApiStatus.Forbidden => "You do not have permission to perform this action.",
        ApiStatus.Unauthorized => "Your session has expired. Please sign in again.",
        ApiStatus.TransportError => "Unable to reach the service right now. Please try again.",
        _ => errorMessage ?? "Something went wrong. Please try again."
    };
}
