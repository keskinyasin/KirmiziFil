using KirmiziFil.Entities;
using Microsoft.EntityFrameworkCore;

namespace KirmiziFil.DataAccess.Repositories;

public class RepairRequestRepository : IRepairRequestRepository
{
    private readonly AppDbContext _context;

    public RepairRequestRepository(AppDbContext context)
    {
        _context = context;
    }

    public async Task AddAsync(RepairRequest request)
    {
        _context.RepairRequests.Add(request);
        await _context.SaveChangesAsync();
    }

    public async Task<(List<RepairRequest> Items, int TotalCount)> GetPageAsync(RepairRequestStatus? status, int page, int pageSize)
    {
        var query = _context.RepairRequests.AsNoTracking();

        query = status is null
            ? query.Where(r => r.Status != RepairRequestStatus.Cancelled)
            : query.Where(r => r.Status == status);

        var total = await query.CountAsync();

        var items = await query
            .Include(r => r.Event)
            .OrderByDescending(r => r.CreatedAt)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync();

        return (items, total);
    }

    public Task<RepairRequest?> GetByIdAsync(int id)
    {
        return _context.RepairRequests
            .Include(r => r.Event)
            .FirstOrDefaultAsync(r => r.Id == id);
    }

    public async Task SaveAsync(RepairRequest request)
    {
        request.UpdatedAt = DateTime.Now;
        await _context.SaveChangesAsync();
    }

    public async Task<Dictionary<RepairRequestStatus, int>> CountByStatusAsync()
    {
        var rows = await _context.RepairRequests
            .GroupBy(r => r.Status)
            .Select(g => new { g.Key, Count = g.Count() })
            .ToListAsync();

        return rows.ToDictionary(r => r.Key, r => r.Count);
    }
}
