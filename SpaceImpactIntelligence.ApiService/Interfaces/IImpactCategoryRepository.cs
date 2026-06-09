using SpaceImpactIntelligence.ApiService.Models;

namespace SpaceImpactIntelligence.ApiService.Interfaces;

public interface IImpactCategoryRepository
{
    Task<IReadOnlyList<ImpactCategory>> GetAllAsync();
    Task<ImpactCategory?> GetByIdAsync(int id);
    Task<ImpactCategory> AddAsync(ImpactCategory category);
    Task<ImpactCategory?> UpdateAsync(ImpactCategory category);
    Task<bool> DeleteAsync(int id);
    Task<int> CountAsync();
}
