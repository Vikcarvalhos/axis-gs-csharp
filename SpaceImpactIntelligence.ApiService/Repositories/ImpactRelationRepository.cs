using Microsoft.EntityFrameworkCore;
using SpaceImpactIntelligence.ApiService.Data;
using SpaceImpactIntelligence.ApiService.Interfaces;
using SpaceImpactIntelligence.ApiService.Models;

namespace SpaceImpactIntelligence.ApiService.Repositories;

public class ImpactRelationRepository : IImpactRelationRepository
{
    private readonly AppDbContext _context;

    public ImpactRelationRepository(AppDbContext context)
    {
        _context = context;
    }

    public async Task<IReadOnlyList<ImpactRelation>> GetAllAsync()
    {
        return await _context.ImpactRelations
            .AsNoTracking()
            .OrderBy(r => r.Id)
            .ToListAsync();
    }

    public async Task<IReadOnlyList<ImpactRelation>> GetByTechnologyIdAsync(int technologyId)
    {
        return await _context.ImpactRelations
            .AsNoTracking()
            .Where(r => r.TechnologyId == technologyId)
            .OrderBy(r => r.Id)
            .ToListAsync();
    }

    public async Task<ImpactRelation> AddAsync(ImpactRelation relation)
    {
        _context.ImpactRelations.Add(relation);
        await _context.SaveChangesAsync();
        return relation;
    }

    public async Task<bool> DeleteAsync(int id)
    {
        var existing = await _context.ImpactRelations.FindAsync(id);
        if (existing is null)
        {
            return false;
        }

        _context.ImpactRelations.Remove(existing);
        await _context.SaveChangesAsync();
        return true;
    }
}
