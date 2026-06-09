using System.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using SpaceImpactIntelligence.Web.ApiClients;
using SpaceImpactIntelligence.Web.Models;

namespace SpaceImpactIntelligence.Web.Controllers;

/// <summary>
/// Hosts the Dashboard home page. The summary cards and the recent-technologies
/// table are populated from independent API calls so a failure in one degrades only
/// that section while the rest of the page still renders.
///
/// Statistics come from <see cref="TechnologyApiClient.GetStatsAsync"/> (the
/// /api/technologies/stats endpoint), matching the design. There is no dedicated
/// "recent" endpoint, so the recent technologies are derived from
/// <see cref="TechnologyApiClient.GetAllAsync"/> ordered by Id descending — Id is the
/// auto-increment creation-order proxy — taking at most five, newest first.
/// </summary>
public class HomeController : Controller
{
    private readonly ILogger<HomeController> _logger;
    private readonly TechnologyApiClient _technologyApiClient;
    private readonly CategoryApiClient _categoryApiClient;

    public HomeController(
        ILogger<HomeController> logger,
        TechnologyApiClient technologyApiClient,
        CategoryApiClient categoryApiClient)
    {
        _logger = logger;
        _technologyApiClient = technologyApiClient;
        _categoryApiClient = categoryApiClient;
    }

    public async Task<IActionResult> Index(CancellationToken cancellationToken)
    {
        var model = new DashboardViewModel();

        var statsResult = await _technologyApiClient.GetStatsAsync(cancellationToken).ConfigureAwait(false);
        if (statsResult.IsSuccess && statsResult.Value is not null)
        {
            model.Statistics = statsResult.Value;
        }
        else
        {
            model.StatsLoadFailed = true;
            model.StatsErrorMessage = statsResult.ErrorMessage ?? "Unable to load dashboard statistics.";
            _logger.LogWarning("Dashboard statistics could not be retrieved: {Status}", statsResult.Status);
        }

        var technologiesResult = await _technologyApiClient.GetAllAsync(cancellationToken).ConfigureAwait(false);
        if (technologiesResult.IsSuccess && technologiesResult.Value is not null)
        {
            model.RecentTechnologies = technologiesResult.Value
                .OrderByDescending(t => t.Id)
                .Take(5)
                .ToList();
        }
        else
        {
            model.RecentLoadFailed = true;
            model.RecentErrorMessage = technologiesResult.ErrorMessage ?? "Unable to load recent technologies.";
            _logger.LogWarning("Recent technologies could not be retrieved: {Status}", technologiesResult.Status);
        }

        return View(model);
    }

    /// <summary>
    /// Server-side JSON feed for the technologies-per-category bar chart.
    /// The browser cannot reach the API directly (the `https://apiservice` logical name
    /// only resolves server-side via Aspire service discovery), so this action proxies
    /// the data through the typed API clients. Combines CategoryApiClient.GetAllAsync
    /// with TechnologyApiClient.GetAllAsync and counts technologies per category.
    /// Returns shape: { labels: [categoryName...], counts: [int...] }.
    /// </summary>
    [HttpGet]
    public async Task<IActionResult> TechnologiesPerCategory(CancellationToken cancellationToken)
    {
        var categoriesResult = await _categoryApiClient.GetAllAsync(cancellationToken).ConfigureAwait(false);
        if (!categoriesResult.IsSuccess || categoriesResult.Value is null)
        {
            _logger.LogWarning("TechnologiesPerCategory: categories retrieval failed: {Status}", categoriesResult.Status);
            return StatusCode(StatusCodes.Status502BadGateway,
                new { error = categoriesResult.ErrorMessage ?? "Unable to load categories." });
        }

        var technologiesResult = await _technologyApiClient.GetAllAsync(cancellationToken).ConfigureAwait(false);
        if (!technologiesResult.IsSuccess || technologiesResult.Value is null)
        {
            _logger.LogWarning("TechnologiesPerCategory: technologies retrieval failed: {Status}", technologiesResult.Status);
            return StatusCode(StatusCodes.Status502BadGateway,
                new { error = technologiesResult.ErrorMessage ?? "Unable to load technologies." });
        }

        var countsByCategory = technologiesResult.Value
            .GroupBy(t => t.CategoryId)
            .ToDictionary(g => g.Key, g => g.Count());

        var categories = categoriesResult.Value.OrderBy(c => c.Id).ToList();
        var labels = categories.Select(c => c.Name).ToList();
        var counts = categories
            .Select(c => countsByCategory.TryGetValue(c.Id, out var count) ? count : 0)
            .ToList();

        return Json(new { labels, counts });
    }

    /// <summary>
    /// Server-side JSON feed for the sector-impact-distribution chart.
    ///
    /// Approach: aggregate impact scores per category across all technologies. We call
    /// TechnologyApiClient.GetAllAsync, then for each technology call
    /// GetImpactAnalysisAsync and sum each category's score (primary sector counts via
    /// its presence; secondary impacts contribute their numeric scores). This produces a
    /// genuine impact-weighted distribution rather than a raw technology count.
    ///
    /// Resilience: individual impact-analysis failures are skipped (the technology simply
    /// contributes nothing) so a single bad technology does not break the whole chart. The
    /// action only returns an error when the initial technologies listing itself fails.
    /// Returns shape: { labels: [sectorName...], scores: [int...] }.
    /// </summary>
    [HttpGet]
    public async Task<IActionResult> SectorImpactDistribution(CancellationToken cancellationToken)
    {
        var technologiesResult = await _technologyApiClient.GetAllAsync(cancellationToken).ConfigureAwait(false);
        if (!technologiesResult.IsSuccess || technologiesResult.Value is null)
        {
            _logger.LogWarning("SectorImpactDistribution: technologies retrieval failed: {Status}", technologiesResult.Status);
            return StatusCode(StatusCodes.Status502BadGateway,
                new { error = technologiesResult.ErrorMessage ?? "Unable to load technologies." });
        }

        var scoresBySector = new Dictionary<string, int>(StringComparer.Ordinal);

        foreach (var technology in technologiesResult.Value)
        {
            var analysisResult = await _technologyApiClient
                .GetImpactAnalysisAsync(technology.Id, cancellationToken)
                .ConfigureAwait(false);

            if (!analysisResult.IsSuccess || analysisResult.Value is null)
            {
                _logger.LogDebug(
                    "SectorImpactDistribution: skipping technology {TechnologyId} ({Status})",
                    technology.Id, analysisResult.Status);
                continue;
            }

            var analysis = analysisResult.Value;

            foreach (var impact in analysis.SecondaryImpacts)
            {
                if (string.IsNullOrWhiteSpace(impact.Name))
                {
                    continue;
                }

                scoresBySector.TryGetValue(impact.Name, out var existing);
                scoresBySector[impact.Name] = existing + impact.Score;
            }

            if (!string.IsNullOrWhiteSpace(analysis.PrimarySector))
            {
                // The primary sector's own numeric score is not carried in the DTO; weight it
                // by the analysis confidence so the dominant sector is reflected in the chart.
                scoresBySector.TryGetValue(analysis.PrimarySector, out var existing);
                scoresBySector[analysis.PrimarySector] = existing + analysis.Confidence;
            }
        }

        var ordered = scoresBySector
            .OrderByDescending(kvp => kvp.Value)
            .ThenBy(kvp => kvp.Key, StringComparer.Ordinal)
            .ToList();

        var labels = ordered.Select(kvp => kvp.Key).ToList();
        var scores = ordered.Select(kvp => kvp.Value).ToList();

        return Json(new { labels, scores });
    }

    /// <summary>
    /// Server-side JSON feed for the impact analysis panel. Proxies
    /// TechnologyApiClient.GetImpactAnalysisAsync for the selected technology; returns
    /// 404 JSON when the technology is missing and an error status otherwise.
    /// </summary>
    [HttpGet]
    public async Task<IActionResult> ImpactAnalysis(int id, CancellationToken cancellationToken)
    {
        var result = await _technologyApiClient.GetImpactAnalysisAsync(id, cancellationToken).ConfigureAwait(false);

        if (result.IsSuccess && result.Value is not null)
        {
            var analysis = result.Value;
            return Json(new
            {
                primarySector = analysis.PrimarySector,
                secondaryImpacts = analysis.SecondaryImpacts.Select(i => new
                {
                    categoryId = i.CategoryId,
                    name = i.Name,
                    score = i.Score
                }),
                confidence = analysis.Confidence
            });
        }

        if (result.Status == ApiStatus.NotFound)
        {
            return NotFound(new { error = result.ErrorMessage ?? "Impact analysis not found for the selected technology." });
        }

        _logger.LogWarning("ImpactAnalysis: retrieval failed for technology {TechnologyId}: {Status}", id, result.Status);
        return StatusCode(StatusCodes.Status502BadGateway,
            new { error = result.ErrorMessage ?? "Unable to load impact analysis." });
    }

    public IActionResult Privacy()
    {
        return View();
    }

    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public IActionResult Error()
    {
        return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
    }
}
