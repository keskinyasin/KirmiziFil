using KirmiziFil.Entities;
using Microsoft.EntityFrameworkCore;

namespace KirmiziFil.DataAccess.Repositories;

public class PushDeviceRepository : IPushDeviceRepository
{
    private readonly AppDbContext _context;

    public PushDeviceRepository(AppDbContext context)
    {
        _context = context;
    }

    public Task<PushDevice?> GetByEndpointAsync(string endpoint)
    {
        return _context.PushDevices.FirstOrDefaultAsync(d => d.Endpoint == endpoint);
    }

    public Task<PushDevice?> GetByIdAsync(int id)
    {
        return _context.PushDevices.FirstOrDefaultAsync(d => d.Id == id);
    }

    public Task<List<PushDevice>> GetForUserAsync(int userId)
    {
        return _context.PushDevices
            .Where(d => d.UserId == userId)
            .OrderByDescending(d => d.CreatedAt)
            .ToListAsync();
    }

    public Task<List<PushDevice>> GetForUsersAsync(IEnumerable<int> userIds)
    {
        var ids = userIds.Distinct().ToList();
        return _context.PushDevices.Where(d => ids.Contains(d.UserId)).ToListAsync();
    }

    public async Task AddAsync(PushDevice device)
    {
        _context.PushDevices.Add(device);
        await _context.SaveChangesAsync();
    }

    public async Task SaveAsync()
    {
        await _context.SaveChangesAsync();
    }

    public async Task DeleteAsync(PushDevice device)
    {
        _context.PushDevices.Remove(device);
        await _context.SaveChangesAsync();
    }
}
