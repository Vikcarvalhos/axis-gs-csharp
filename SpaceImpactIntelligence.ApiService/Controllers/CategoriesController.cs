using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SpaceImpactIntelligence.ApiService.DTOs;
using SpaceImpactIntelligence.ApiService.Interfaces;
using SpaceImpactIntelligence.ApiService.Models;
using SpaceImpactIntelligence.ApiService.Validation;

namespace SpaceImpactIntelligence.ApiService.Controllers;

/// <summary>
/// CRUD endpoints for impact categories.
///
/// Reads (GET) require any authenticated role (Researcher or Administrator);
/// writes (POST/PUT/DELETE) require the Administrator role. Data access is
/// performed exclusively through the injected <see cref="IImpactCategoryRepository"/>
/// — the controller never touches the EF Core DbContext.
/// </summary>
[ApiController]
[Route("api/categories")]
public class CategoriesController : ControllerBase
{
    private readonly IImpactCategoryRepository _repository;

    public CategoriesController(IImpactCategoryRepository repository)
    {
        _repository = repository;
    }

    /// <summary>Returns the list of impact categories.</summary>
    [HttpGet]
    [Authorize(Policy = "ResearcherOrAdministrator")]
    public async Task<ActionResult<IReadOnlyList<CategoryDto>>> GetAll()
    {
        var categories = await _repository.GetAllAsync();
        var dtos = categories.Select(ToDto).ToList();
        return Ok(dtos);
    }

    /// <summary>Returns a single category by id, or 404 when it does not exist.</summary>
    [HttpGet("{id:int}")]
    [Authorize(Policy = "ResearcherOrAdministrator")]
    public async Task<ActionResult<CategoryDto>> GetById(int id)
    {
        var category = await _repository.GetByIdAsync(id);
        if (category is null)
        {
            return NotFound();
        }

        return Ok(ToDto(category));
    }

    /// <summary>
    /// Creates a category. The Name must contain at least one non-whitespace character;
    /// an invalid Name is rejected with 400 and nothing is persisted.
    /// </summary>
    [HttpPost]
    [Authorize(Policy = "AdministratorOnly")]
    public async Task<ActionResult<CategoryDto>> Create([FromBody] CategoryDto input)
    {
        var validation = CategoryValidator.Validate(input.Name);
        if (!validation.IsValid)
        {
            return BadRequest(ToErrorBody(validation));
        }

        var created = await _repository.AddAsync(new ImpactCategory
        {
            Name = input.Name,
            Description = input.Description
        });

        var dto = ToDto(created);
        return CreatedAtAction(nameof(GetById), new { id = dto.Id }, dto);
    }

    /// <summary>
    /// Updates an existing category. Returns 404 when the category does not exist,
    /// 400 when the Name is empty, otherwise 200 with the updated category.
    /// </summary>
    [HttpPut("{id:int}")]
    [Authorize(Policy = "AdministratorOnly")]
    public async Task<ActionResult<CategoryDto>> Update(int id, [FromBody] CategoryDto input)
    {
        var existing = await _repository.GetByIdAsync(id);
        if (existing is null)
        {
            return NotFound();
        }

        var validation = CategoryValidator.Validate(input.Name);
        if (!validation.IsValid)
        {
            return BadRequest(ToErrorBody(validation));
        }

        existing.Name = input.Name;
        existing.Description = input.Description;

        var updated = await _repository.UpdateAsync(existing);
        if (updated is null)
        {
            return NotFound();
        }

        return Ok(ToDto(updated));
    }

    /// <summary>Deletes a category, or returns 404 when it does not exist.</summary>
    [HttpDelete("{id:int}")]
    [Authorize(Policy = "AdministratorOnly")]
    public async Task<IActionResult> Delete(int id)
    {
        var deleted = await _repository.DeleteAsync(id);
        if (!deleted)
        {
            return NotFound();
        }

        return NoContent();
    }

    private static CategoryDto ToDto(ImpactCategory category) =>
        new(category.Id, category.Name, category.Description);

    /// <summary>
    /// Shapes a domain validation failure into the API's consistent error body
    /// (<c>error</c> message plus the offending <c>fields</c>), matching the
    /// centralized error-handling middleware contract.
    /// </summary>
    private static object ToErrorBody(ValidationResult validation) => new
    {
        error = "Validation failed.",
        fields = validation.Errors.Select(e => e.Field).Distinct().ToArray(),
        details = validation.Errors.Select(e => new { e.Field, e.Message }).ToArray()
    };
}
