using SpaceImpactIntelligence.ApiService.DTOs;

namespace SpaceImpactIntelligence.ApiService.Interfaces;

public interface IStatisticsService
{
    Task<StatisticsDto> GetStatisticsAsync();
}
