using SpaceImpactIntelligence.ApiService.Models;

namespace SpaceImpactIntelligence.ApiService.Interfaces;

public interface ITechnologyRepository
{
    Task<IReadOnlyList<Technology>> GetAllAsync();
    Task<IReadOnlyList<Technology>> GetRecentAsync(int count);
    Task<Technology?> GetByIdAsync(int id);
    Task<Technology> AddAsync(Technology technology);
    Task<Technology?> UpdateAsync(Technology technology);
    Task<bool> DeleteAsync(int id);
    Task<int> CountAsync();
}
