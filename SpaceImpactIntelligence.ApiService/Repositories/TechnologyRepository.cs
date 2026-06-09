using Microsoft.EntityFrameworkCore;
using SpaceImpactIntelligence.ApiService.Data;
using SpaceImpactIntelligence.ApiService.Interfaces;
using SpaceImpactIntelligence.ApiService.Models;

namespace SpaceImpactIntelligence.ApiService.Repositories;

public class TechnologyRepository : ITechnologyRepository
{
    private readonly AppDbContext _context;

    public TechnologyRepository(AppDbContext context)
    {
        _context = context;
    }

    public async Task<IReadOnlyList<Technology>> GetAllAsync()
    {
        return await _context.Technologies
            .AsNoTracking()
            .OrderBy(t => t.Id)
            .ToListAsync();
    }

    public async Task<IReadOnlyList<Technology>> GetRecentAsync(int count)
    {
        if (count <= 0)
        {
            return Array.Empty<Technology>();
        }

        return await _context.Technologies
            .AsNoTracking()
            .OrderByDescending(t => t.Id)
            .Take(count)
            .ToListAsync();
    }

    public async Task<Technology?> GetByIdAsync(int id)
    {
        return await _context.Technologies.FindAsync(id);
    }

    public async Task<Technology> AddAsync(Technology technology)
    {
        _context.Technologies.Add(technology);
        await _context.SaveChangesAsync();
        return technology;
    }

    public async Task<Technology?> UpdateAsync(Technology technology)
    {
        var existing = await _context.Technologies.FindAsync(technology.Id);
        if (existing is null)
        {
            return null;
        }

        existing.Name = technology.Name;
        existing.Description = technology.Description;
        existing.SpaceMission = technology.SpaceMission;
        existing.CreationYear = technology.CreationYear;
        existing.CategoryId = technology.CategoryId;

        await _context.SaveChangesAsync();
        return existing;
    }

    public async Task<bool> DeleteAsync(int id)
    {
        var existing = await _context.Technologies.FindAsync(id);
        if (existing is null)
        {
            return false;
        }

        _context.Technologies.Remove(existing);
        await _context.SaveChangesAsync();
        return true;
    }

    public async Task<int> CountAsync()
    {
        return await _context.Technologies.CountAsync();
    }
}
