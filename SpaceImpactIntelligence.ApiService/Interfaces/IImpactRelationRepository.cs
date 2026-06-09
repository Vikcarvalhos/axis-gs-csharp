using SpaceImpactIntelligence.ApiService.Models;

namespace SpaceImpactIntelligence.ApiService.Interfaces;

public interface IImpactRelationRepository
{
    Task<IReadOnlyList<ImpactRelation>> GetAllAsync();
    Task<IReadOnlyList<ImpactRelation>> GetByTechnologyIdAsync(int technologyId);
    Task<ImpactRelation> AddAsync(ImpactRelation relation);
    Task<bool> DeleteAsync(int id);
}
