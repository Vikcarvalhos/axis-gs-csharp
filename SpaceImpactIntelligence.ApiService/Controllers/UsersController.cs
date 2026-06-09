using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SpaceImpactIntelligence.ApiService.DTOs;
using SpaceImpactIntelligence.ApiService.Interfaces;
using SpaceImpactIntelligence.ApiService.Mapping;
using SpaceImpactIntelligence.ApiService.Models;
using SpaceImpactIntelligence.ApiService.Validation;
using IAuthenticationService = SpaceImpactIntelligence.ApiService.Interfaces.IAuthenticationService;

namespace SpaceImpactIntelligence.ApiService.Controllers;

/// <summary>
/// CRUD endpoints for managing users. Every route in this controller is restricted to
/// Administrators via the controller-level <c>AdministratorOnly</c> policy.
/// Data is obtained exclusively through the injected <see cref="IUserRepository"/>,
/// <see cref="UserValidator"/>, and <see cref="IAuthenticationService"/> — never the DbContext.
/// All responses use <see cref="UserDto"/>, which never carries the password hash.
/// </summary>
[ApiController]
[Route("api/users")]
[Authorize(Policy = "AdministratorOnly")]
public class UsersController : ControllerBase
{
    private readonly IUserRepository _userRepository;
    private readonly UserValidator _userValidator;
    private readonly IAuthenticationService _authenticationService;

    public UsersController(
        IUserRepository userRepository,
        UserValidator userValidator,
        IAuthenticationService authenticationService)
    {
        _userRepository = userRepository;
        _userValidator = userValidator;
        _authenticationService = authenticationService;
    }

    /// <summary>
    /// Returns all users as <see cref="UserDto"/> projections.
    /// </summary>
    [HttpGet]
    public async Task<ActionResult<IEnumerable<UserDto>>> GetAll()
    {
        var users = await _userRepository.GetAllAsync();
        return Ok(users.ToDtoList());
    }

    /// <summary>
    /// Returns the user with the given id, or 404 when it does not exist.
    /// </summary>
    [HttpGet("{id:int}")]
    public async Task<ActionResult<UserDto>> GetById(int id)
    {
        var user = await _userRepository.GetByIdAsync(id);
        if (user is null)
        {
            return NotFound();
        }

        return Ok(user.ToDto());
    }

    /// <summary>
    /// Creates a new user. Invalid input returns 400 with the violated fields and nothing is
    /// persisted; on success the password is hashed and the created user is returned as a
    /// <see cref="UserDto"/> (without the hash) via 201 CreatedAtAction.
    /// </summary>
    [HttpPost]
    public async Task<ActionResult<UserDto>> Create([FromBody] CreateUserDto createDto)
    {
        var validation = await _userValidator.ValidateAsync(createDto);
        if (!validation.IsValid)
        {
            return BadRequest(ToErrorResponse(validation));
        }

        var user = new User
        {
            Name = createDto.Name,
            Email = createDto.Email,
            Role = createDto.Role,
            PasswordHash = _authenticationService.HashPassword(createDto.Password)
        };

        var created = await _userRepository.AddAsync(user);

        return CreatedAtAction(nameof(GetById), new { id = created.Id }, created.ToDto());
    }

    /// <summary>
    /// Updates an existing user. Returns 404 when the user does not exist, 400 on invalid input,
    /// otherwise applies the changes (re-hashing the password) and returns the updated
    /// <see cref="UserDto"/>.
    /// </summary>
    [HttpPut("{id:int}")]
    public async Task<ActionResult<UserDto>> Update(int id, [FromBody] CreateUserDto createDto)
    {
        var existing = await _userRepository.GetByIdAsync(id);
        if (existing is null)
        {
            return NotFound();
        }

        var validation = await _userValidator.ValidateAsync(createDto, excludingUserId: id);
        if (!validation.IsValid)
        {
            return BadRequest(ToErrorResponse(validation));
        }

        existing.Name = createDto.Name;
        existing.Email = createDto.Email;
        existing.Role = createDto.Role;
        existing.PasswordHash = _authenticationService.HashPassword(createDto.Password);

        var updated = await _userRepository.UpdateAsync(existing);
        if (updated is null)
        {
            return NotFound();
        }

        return Ok(updated.ToDto());
    }

    /// <summary>
    /// Deletes the user with the given id. Returns 404 when it does not exist, otherwise 204 No
    /// Content.
    /// </summary>
    [HttpDelete("{id:int}")]
    public async Task<IActionResult> Delete(int id)
    {
        var deleted = await _userRepository.DeleteAsync(id);
        if (!deleted)
        {
            return NotFound();
        }

        return NoContent();
    }

    private static object ToErrorResponse(ValidationResult validation) => new
    {
        errors = validation.Errors.Select(e => new { field = e.Field, message = e.Message })
    };
}
