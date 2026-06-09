using SpaceImpactIntelligence.ApiService.Services;

namespace SpaceImpactIntelligence.ApiService.Interfaces;

public interface IImpactAnalysisService
{
    Task<ImpactAnalysisResult> AnalyzeAsync(int technologyId);
}
