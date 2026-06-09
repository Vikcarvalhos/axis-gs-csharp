using SpaceImpactIntelligence.ApiService.DTOs;
using SpaceImpactIntelligence.ApiService.Interfaces;
using SpaceImpactIntelligence.ApiService.Models;

namespace SpaceImpactIntelligence.ApiService.Services;

public class ImpactAnalysisService : IImpactAnalysisService
{
    private readonly ITechnologyRepository _technologyRepository;
    private readonly IImpactRelationRepository _relationRepository;
    private readonly IImpactCategoryRepository _categoryRepository;

    public ImpactAnalysisService(
        ITechnologyRepository technologyRepository,
        IImpactRelationRepository relationRepository,
        IImpactCategoryRepository categoryRepository)
    {
        _technologyRepository = technologyRepository;
        _relationRepository = relationRepository;
        _categoryRepository = categoryRepository;
    }

    public async Task<ImpactAnalysisResult> AnalyzeAsync(int technologyId)
    {
        var technology = await _technologyRepository.GetByIdAsync(technologyId);
        if (technology is null)
        {
            return ImpactAnalysisResult.NotFound();
        }

        var relations = await _relationRepository.GetByTechnologyIdAsync(technologyId);

        var categories = await _categoryRepository.GetAllAsync();
        var categoryNames = new Dictionary<int, string>();
        foreach (var category in categories)
        {
            categoryNames[category.Id] = category.Name;
        }

        var analysis = ComputeAnalysis(relations, categoryNames);
        return ImpactAnalysisResult.Of(analysis);
    }

    /// <summary>
    /// Maps an impact level to its numeric weight: Low=1, Medium=2, High=3.
    /// Unrecognized levels map to 0 so they do not influence scoring.
    /// </summary>
    public static int WeightOf(string? impactLevel) => impactLevel switch
    {
        "Low" => 1,
        "Medium" => 2,
        "High" => 3,
        _ => 0
    };

    /// <summary>
    /// Pure scoring over a single technology's relations.
    /// <para>
    /// Each category referenced by the relations gets a score equal to the sum of the mapped
    /// weights (Low=1, Medium=2, High=3) of that technology's relations for the category.
    /// </para>
    /// <para>
    /// <c>primarySector</c> is the Name of the highest-scoring category; ties are broken by the
    /// lowest CategoryId. <c>secondaryImpacts</c> are the categories with score &gt; 0 excluding the
    /// primary, ordered by descending score then ascending CategoryId. <c>confidence</c> is
    /// <c>round(primaryScore / totalScore * 100)</c> using round-half-away-from-zero, clamped to
    /// [0, 100], where totalScore is the sum of ALL category scores.
    /// </para>
    /// <para>
    /// When the technology has no relations (or none contribute a positive score), the result is an
    /// empty primary sector, an empty secondary-impacts list, and a confidence of zero.
    /// </para>
    /// Category names are resolved from <paramref name="categoryNames"/>; a category referenced by a
    /// relation but missing from the map resolves to an empty name.
    /// </summary>
    public static ImpactAnalysisDto ComputeAnalysis(
        IEnumerable<ImpactRelation> relations,
        IReadOnlyDictionary<int, string> categoryNames)
    {
        // Aggregate scores per category. Insertion-order-independent: tie-breaks use CategoryId.
        var scoreByCategoryId = new Dictionary<int, int>();
        foreach (var relation in relations)
        {
            scoreByCategoryId.TryGetValue(relation.CategoryId, out var current);
            scoreByCategoryId[relation.CategoryId] = current + WeightOf(relation.ImpactLevel);
        }

        // Keep only categories that contribute a positive score.
        var scored = scoreByCategoryId
            .Where(kvp => kvp.Value > 0)
            .ToList();

        if (scored.Count == 0)
        {
            return new ImpactAnalysisDto(string.Empty, Array.Empty<CategoryImpactDto>(), 0);
        }

        var totalScore = scored.Sum(kvp => kvp.Value);

        // Primary: highest score, tie-break by lowest CategoryId.
        var primary = scored
            .OrderByDescending(kvp => kvp.Value)
            .ThenBy(kvp => kvp.Key)
            .First();

        var primaryName = categoryNames.TryGetValue(primary.Key, out var name) ? name : string.Empty;
        var primaryScore = primary.Value;

        // Secondary: score > 0 excluding primary, descending score then ascending CategoryId.
        var secondaryImpacts = scored
            .Where(kvp => kvp.Key != primary.Key)
            .OrderByDescending(kvp => kvp.Value)
            .ThenBy(kvp => kvp.Key)
            .Select(kvp => new CategoryImpactDto(
                kvp.Key,
                categoryNames.TryGetValue(kvp.Key, out var n) ? n : string.Empty,
                kvp.Value))
            .ToList();

        var confidence = (int)Math.Round(
            (double)primaryScore / totalScore * 100,
            MidpointRounding.AwayFromZero);
        confidence = Math.Clamp(confidence, 0, 100);

        return new ImpactAnalysisDto(primaryName, secondaryImpacts, confidence);
    }
}
