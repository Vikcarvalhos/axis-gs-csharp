namespace SpaceImpactIntelligence.ApiService.DTOs;

public record CreateTechnologyDto(string Name, string? Description, string? SpaceMission, int CreationYear, int CategoryId);
