using SpaceImpactIntelligence.ApiService.DTOs;

namespace SpaceImpactIntelligence.ApiService.Services;

/// <summary>
/// Result of an impact analysis request. <see cref="Found"/> distinguishes a non-existent
/// technology (Found = false, so the controller can return 404) from an existing technology
/// that has no relations (Found = true with an empty/empty/0 <see cref="Analysis"/>).
/// </summary>
public record ImpactAnalysisResult(bool Found, ImpactAnalysisDto Analysis)
{
    /// <summary>An empty analysis (empty primary sector, no secondary impacts, zero confidence).</summary>
    public static readonly ImpactAnalysisDto EmptyAnalysis =
        new(string.Empty, Array.Empty<CategoryImpactDto>(), 0);

    /// <summary>Creates a not-found result for a non-existent technology.</summary>
    public static ImpactAnalysisResult NotFound() => new(false, EmptyAnalysis);

    /// <summary>Creates a found result wrapping the computed analysis.</summary>
    public static ImpactAnalysisResult Of(ImpactAnalysisDto analysis) => new(true, analysis);
}
