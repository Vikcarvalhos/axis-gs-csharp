namespace SpaceImpactIntelligence.ApiService.DTOs;

public record TechnologyDto(int Id, string Name, string? Description, string? SpaceMission, int CreationYear, int CategoryId);
