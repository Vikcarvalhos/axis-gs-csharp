using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SpaceImpactIntelligence.ApiService.DTOs;
using SpaceImpactIntelligence.ApiService.Interfaces;
using SpaceImpactIntelligence.ApiService.Models;
using SpaceImpactIntelligence.ApiService.Validation;

namespace SpaceImpactIntelligence.ApiService.Controllers;

/// <summary>
/// CRUD endpoints for managing <see cref="Technology"/> resources.
///
/// Read endpoints require the "ResearcherOrAdministrator" policy; create/update/delete
/// require the "AdministratorOnly" policy. All data access flows exclusively through the
/// injected <see cref="ITechnologyRepository"/> and <see cref="TechnologyValidator"/> —
/// the controller never touches AppDbContext directly.
///
/// Routes that take an id use the {id:int} constraint so future literal sub-routes such
/// as "stats" can be added to this controller without ambiguity.
/// </summary>
[ApiController]
[Route("api/technologies")]
public class TechnologiesController : ControllerBase
{
    private readonly ITechnologyRepository _repository;
    private readonly TechnologyValidator _validator;
    private readonly IStatisticsService _statisticsService;
    private readonly IImpactAnalysisService _impactAnalysisService;

    public TechnologiesController(
        ITechnologyRepository repository,
        TechnologyValidator validator,
        IStatisticsService statisticsService,
        IImpactAnalysisService impactAnalysisService)
    {
        _repository = repository;
        _validator = validator;
        _statisticsService = statisticsService;
        _impactAnalysisService = impactAnalysisService;
    }

    /// <summary>
    /// Returns aggregate platform statistics.
    ///
    /// Defined on the literal "stats" route. Because the id-based GET uses the {id:int}
    /// constraint, the non-integer literal "stats" never matches it, so the two coexist
    /// without route ambiguity.
    /// </summary>
    [HttpGet("stats")]
    [Authorize(Policy = "ResearcherOrAdministrator")]
    [ProducesResponseType(typeof(StatisticsDto), StatusCodes.Status200OK)]
    public async Task<ActionResult<StatisticsDto>> GetStatistics()
    {
        var statistics = await _statisticsService.GetStatisticsAsync();
        return Ok(statistics);
    }

    /// <summary>
    /// Returns the impact analysis for a technology, or 404 when the technology does not
    /// exist.
    /// </summary>
    [HttpGet("{id:int}/impact-analysis")]
    [Authorize(Policy = "ResearcherOrAdministrator")]
    [ProducesResponseType(typeof(ImpactAnalysisDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<ImpactAnalysisDto>> GetImpactAnalysis(int id)
    {
        var result = await _impactAnalysisService.AnalyzeAsync(id);
        if (!result.Found)
        {
            return NotFound(new ErrorResponse($"Technology with id {id} was not found."));
        }

        return Ok(result.Analysis);
    }

    /// <summary>
    /// Returns every technology. Responds with an empty list when none exist.
    /// </summary>
    [HttpGet]
    [Authorize(Policy = "ResearcherOrAdministrator")]
    [ProducesResponseType(typeof(IEnumerable<TechnologyDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult<IEnumerable<TechnologyDto>>> GetAll()
    {
        var technologies = await _repository.GetAllAsync();
        return Ok(technologies.Select(ToDto));
    }

    /// <summary>
    /// Returns a single technology by id, or 404 when it does not exist.
    /// </summary>
    [HttpGet("{id:int}")]
    [Authorize(Policy = "ResearcherOrAdministrator")]
    [ProducesResponseType(typeof(TechnologyDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<TechnologyDto>> GetById(int id)
    {
        var technology = await _repository.GetByIdAsync(id);
        if (technology is null)
        {
            return NotFound(new ErrorResponse($"Technology with id {id} was not found."));
        }

        return Ok(ToDto(technology));
    }

    /// <summary>
    /// Creates a technology after validation. Invalid input returns 400 with the violated
    /// fields and is not persisted; valid input returns 201 with the created resource.
    /// </summary>
    [HttpPost]
    [Authorize(Policy = "AdministratorOnly")]
    [ProducesResponseType(typeof(TechnologyDto), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<TechnologyDto>> Create([FromBody] CreateTechnologyDto request)
    {
        var validation = await _validator.ValidateAsync(request);
        if (!validation.IsValid)
        {
            return BadRequest(ToErrorResponse(validation));
        }

        var created = await _repository.AddAsync(ToEntity(request));
        return CreatedAtAction(nameof(GetById), new { id = created.Id }, ToDto(created));
    }

    /// <summary>
    /// Updates an existing technology. Returns 404 when missing, 400 with the violated
    /// fields when invalid, or 200 with the updated resource when valid.
    /// </summary>
    [HttpPut("{id:int}")]
    [Authorize(Policy = "AdministratorOnly")]
    [ProducesResponseType(typeof(TechnologyDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<TechnologyDto>> Update(int id, [FromBody] CreateTechnologyDto request)
    {
        var existing = await _repository.GetByIdAsync(id);
        if (existing is null)
        {
            return NotFound(new ErrorResponse($"Technology with id {id} was not found."));
        }

        var validation = await _validator.ValidateAsync(request);
        if (!validation.IsValid)
        {
            return BadRequest(ToErrorResponse(validation));
        }

        existing.Name = request.Name;
        existing.Description = request.Description;
        existing.SpaceMission = request.SpaceMission;
        existing.CreationYear = request.CreationYear;
        existing.CategoryId = request.CategoryId;

        var updated = await _repository.UpdateAsync(existing);
        if (updated is null)
        {
            // The row disappeared between the existence check and the update.
            return NotFound(new ErrorResponse($"Technology with id {id} was not found."));
        }

        return Ok(ToDto(updated));
    }

    /// <summary>
    /// Deletes a technology. Returns 404 when missing, otherwise 204 No Content.
    /// </summary>
    [HttpDelete("{id:int}")]
    [Authorize(Policy = "AdministratorOnly")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Delete(int id)
    {
        var deleted = await _repository.DeleteAsync(id);
        if (!deleted)
        {
            return NotFound(new ErrorResponse($"Technology with id {id} was not found."));
        }

        return NoContent();
    }

    private static TechnologyDto ToDto(Technology technology) =>
        new(technology.Id, technology.Name, technology.Description, technology.SpaceMission, technology.CreationYear, technology.CategoryId);

    private static Technology ToEntity(CreateTechnologyDto request) =>
        new()
        {
            Name = request.Name,
            Description = request.Description,
            SpaceMission = request.SpaceMission,
            CreationYear = request.CreationYear,
            CategoryId = request.CategoryId
        };

    private static ErrorResponse ToErrorResponse(ValidationResult validation) =>
        new("Validation failed for the submitted technology.", validation.Errors.Select(e => e.Field).Distinct().ToArray());

    /// <summary>
    /// Consistent JSON error body matching the shape used by the error-handling middleware:
    /// a human-readable message plus the offending field names (empty when not field-scoped).
    /// </summary>
    private sealed record ErrorResponse(string Error, IReadOnlyList<string> Fields)
    {
        public ErrorResponse(string error) : this(error, Array.Empty<string>())
        {
        }
    }
}
