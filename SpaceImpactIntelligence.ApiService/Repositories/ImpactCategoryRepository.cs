using Microsoft.EntityFrameworkCore;
using SpaceImpactIntelligence.ApiService.Data;
using SpaceImpactIntelligence.ApiService.Interfaces;
using SpaceImpactIntelligence.ApiService.Models;

namespace SpaceImpactIntelligence.ApiService.Repositories;

public class ImpactCategoryRepository : IImpactCategoryRepository
{
    private readonly AppDbContext _context;

    public ImpactCategoryRepository(AppDbContext context)
    {
        _context = context;
    }

    public async Task<IReadOnlyList<ImpactCategory>> GetAllAsync()
    {
        return await _context.ImpactCategories
            .AsNoTracking()
            .OrderBy(c => c.Id)
            .ToListAsync();
    }

    public async Task<ImpactCategory?> GetByIdAsync(int id)
    {
        return await _context.ImpactCategories.FindAsync(id);
    }

    public async Task<ImpactCategory> AddAsync(ImpactCategory category)
    {
        _context.ImpactCategories.Add(category);
        await _context.SaveChangesAsync();
        return category;
    }

    public async Task<ImpactCategory?> UpdateAsync(ImpactCategory category)
    {
        var existing = await _context.ImpactCategories.FindAsync(category.Id);
        if (existing is null)
        {
            return null;
        }

        existing.Name = category.Name;
        existing.Description = category.Description;

        await _context.SaveChangesAsync();
        return existing;
    }

    public async Task<bool> DeleteAsync(int id)
    {
        var existing = await _context.ImpactCategories.FindAsync(id);
        if (existing is null)
        {
            return false;
        }

        _context.ImpactCategories.Remove(existing);
        await _context.SaveChangesAsync();
        return true;
    }

    public async Task<int> CountAsync()
    {
        return await _context.ImpactCategories.CountAsync();
    }
}
