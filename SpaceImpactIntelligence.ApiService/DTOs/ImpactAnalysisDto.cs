namespace SpaceImpactIntelligence.ApiService.DTOs;

public record ImpactAnalysisDto(string PrimarySector, IReadOnlyList<CategoryImpactDto> SecondaryImpacts, int Confidence);
