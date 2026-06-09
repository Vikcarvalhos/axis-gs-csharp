using SpaceImpactIntelligence.Web.Models.Api;

namespace SpaceImpactIntelligence.Web.Models;

/// <summary>
/// Backing model for the Dashboard home page.
///
/// The summary-card statistics and the recent-technologies table are loaded from
/// independent API calls, so each can fail on its own. The view inspects
/// <see cref="StatsLoadFailed"/> and <see cref="RecentLoadFailed"/> to render an
/// error indication for just the affected section while still rendering the rest of
/// the page. The Chart.js charts and the impact-analysis panel are rendered as empty
/// containers here; their data is wired up separately.
/// </summary>
public class DashboardViewModel
{
    /// <summary>Aggregate totals shown on the summary cards; null when <see cref="StatsLoadFailed"/> is true.</summary>
    public StatisticsDto? Statistics { get; set; }

    /// <summary>True when the /api/technologies/stats call did not succeed.</summary>
    public bool StatsLoadFailed { get; set; }

    /// <summary>Localized error indication shown in place of the summary-card values when stats failed.</summary>
    public string? StatsErrorMessage { get; set; }

    /// <summary>At most the five most recently created technologies, newest first.</summary>
    public IReadOnlyList<TechnologyDto> RecentTechnologies { get; set; } = Array.Empty<TechnologyDto>();

    /// <summary>True when the technologies list used to derive the recent table could not be loaded.</summary>
    public bool RecentLoadFailed { get; set; }

    /// <summary>Error indication shown for the recent-technologies section when it failed to load.</summary>
    public string? RecentErrorMessage { get; set; }
}
