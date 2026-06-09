using SpaceImpactIntelligence.ApiService.DTOs;
using SpaceImpactIntelligence.ApiService.Interfaces;
using SpaceImpactIntelligence.ApiService.Models;

namespace SpaceImpactIntelligence.ApiService.Services;

public class StatisticsService : IStatisticsService
{
    private readonly ITechnologyRepository _technologyRepository;
    private readonly IImpactCategoryRepository _categoryRepository;
    private readonly IUserRepository _userRepository;
    private readonly IImpactRelationRepository _relationRepository;

    public StatisticsService(
        ITechnologyRepository technologyRepository,
        IImpactCategoryRepository categoryRepository,
        IUserRepository userRepository,
        IImpactRelationRepository relationRepository)
    {
        _technologyRepository = technologyRepository;
        _categoryRepository = categoryRepository;
        _userRepository = userRepository;
        _relationRepository = relationRepository;
    }

    public async Task<StatisticsDto> GetStatisticsAsync()
    {
        var totalTechnologies = await _technologyRepository.CountAsync();
        var totalCategories = await _categoryRepository.CountAsync();
        var totalUsers = await _userRepository.CountAsync();

        var categories = await _categoryRepository.GetAllAsync();
        var relations = await _relationRepository.GetAllAsync();

        var mostImpactedSector = ComputeMostImpactedSector(categories, relations);

        return new StatisticsDto(totalTechnologies, totalCategories, totalUsers, mostImpactedSector);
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
    /// Computes the most impacted sector: the category Name with the highest sum of mapped
    /// impact-level weights across all relations. Relations reference categories by CategoryId;
    /// only categories that exist in <paramref name="categories"/> are considered. Ties are broken
    /// by the alphabetically first Name using ordinal (case-sensitive) ascending comparison.
    /// Returns an empty string when there are no relations.
    /// </summary>
    public static string ComputeMostImpactedSector(
        IEnumerable<ImpactCategory> categories,
        IEnumerable<ImpactRelation> relations)
    {
        var relationList = relations as IReadOnlyCollection<ImpactRelation> ?? relations.ToList();
        if (relationList.Count == 0)
        {
            return string.Empty;
        }

        var categoriesById = new Dictionary<int, ImpactCategory>();
        foreach (var category in categories)
        {
            categoriesById[category.Id] = category;
        }

        var scoreByCategoryId = new Dictionary<int, int>();
        foreach (var relation in relationList)
        {
            if (!categoriesById.ContainsKey(relation.CategoryId))
            {
                continue;
            }

            scoreByCategoryId.TryGetValue(relation.CategoryId, out var current);
            scoreByCategoryId[relation.CategoryId] = current + WeightOf(relation.ImpactLevel);
        }

        if (scoreByCategoryId.Count == 0)
        {
            return string.Empty;
        }

        string? bestName = null;
        var bestScore = int.MinValue;

        foreach (var entry in scoreByCategoryId)
        {
            var name = categoriesById[entry.Key].Name;
            var score = entry.Value;

            if (score > bestScore ||
                (score == bestScore && string.CompareOrdinal(name, bestName) < 0))
            {
                bestScore = score;
                bestName = name;
            }
        }

        return bestName ?? string.Empty;
    }
}
