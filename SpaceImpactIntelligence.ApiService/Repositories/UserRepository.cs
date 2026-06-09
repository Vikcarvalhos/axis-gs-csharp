using Microsoft.EntityFrameworkCore;
using SpaceImpactIntelligence.ApiService.Data;
using SpaceImpactIntelligence.ApiService.Interfaces;
using SpaceImpactIntelligence.ApiService.Models;

namespace SpaceImpactIntelligence.ApiService.Repositories;

public class UserRepository : IUserRepository
{
    private readonly AppDbContext _context;

    public UserRepository(AppDbContext context)
    {
        _context = context;
    }

    public async Task<IReadOnlyList<User>> GetAllAsync()
    {
        return await _context.Users
            .AsNoTracking()
            .OrderBy(u => u.Id)
            .ToListAsync();
    }

    public async Task<User?> GetByIdAsync(int id)
    {
        return await _context.Users.FindAsync(id);
    }

    public async Task<User?> GetByEmailAsync(string email)
    {
        return await _context.Users
            .FirstOrDefaultAsync(u => u.Email.ToLower() == email.ToLower());
    }

    public async Task<User> AddAsync(User user)
    {
        _context.Users.Add(user);
        await _context.SaveChangesAsync();
        return user;
    }

    public async Task<User?> UpdateAsync(User user)
    {
        var existing = await _context.Users.FindAsync(user.Id);
        if (existing is null)
        {
            return null;
        }

        existing.Name = user.Name;
        existing.Email = user.Email;
        existing.PasswordHash = user.PasswordHash;
        existing.Role = user.Role;

        await _context.SaveChangesAsync();
        return existing;
    }

    public async Task<bool> DeleteAsync(int id)
    {
        var existing = await _context.Users.FindAsync(id);
        if (existing is null)
        {
            return false;
        }

        _context.Users.Remove(existing);
        await _context.SaveChangesAsync();
        return true;
    }

    public async Task<int> CountAsync()
    {
        return await _context.Users.CountAsync();
    }

    public async Task<bool> EmailExistsAsync(string email, int? excludingUserId = null)
    {
        var query = _context.Users
            .Where(u => u.Email.ToLower() == email.ToLower());

        if (excludingUserId.HasValue)
        {
            query = query.Where(u => u.Id != excludingUserId.Value);
        }

        return await query.AnyAsync();
    }
}
