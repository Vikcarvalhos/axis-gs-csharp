namespace SpaceImpactIntelligence.Web.Models.Api;

// Client-side DTO records mirroring the ApiService contract shapes.
// The Web project intentionally does NOT reference the ApiService project,
// so these lightweight records replicate just the wire shapes the clients exchange.

public record TechnologyDto(int Id, string Name, string? Description, string? SpaceMission, int CreationYear, int CategoryId);

public record CreateTechnologyDto(string Name, string? Description, string? SpaceMission, int CreationYear, int CategoryId);

public record CategoryDto(int Id, string Name, string? Description);

public record CreateCategoryDto(string Name, string? Description);

public record UserDto(int Id, string Name, string Email, string Role);

public record CreateUserDto(string Name, string Email, string Role, string Password);

public record StatisticsDto(int TotalTechnologies, int TotalCategories, int TotalUsers, string MostImpactedSector);

public record CategoryImpactDto(int CategoryId, string Name, int Score);

public record ImpactAnalysisDto(string PrimarySector, IReadOnlyList<CategoryImpactDto> SecondaryImpacts, int Confidence);

public record LoginDto(string Email, string Password);

/// <summary>
/// Shape of the API's error body returned on non-success responses
/// (e.g. 400 validation, 404 not-found): a human-readable message plus offending field names.
/// </summary>
public record ApiErrorResponse(string? Error, IReadOnlyList<string>? Fields);

/// <summary>
/// Minimal success body returned by POST /api/auth/login.
/// </summary>
public record LoginResponse(string Role);
