using System.Data;
using KirmiziFil.Web.Data;
using KirmiziFil.Web.Entities;
using Microsoft.EntityFrameworkCore;

namespace KirmiziFil.Web.Repositories;

public class WorkshopRepository : IWorkshopRepository
{
    private readonly AppDbContext _context;

    public WorkshopRepository(AppDbContext context)
    {
        _context = context;
    }

    private IQueryable<Workshop> OpenWorkshops(DateTime from)
    {
        return _context.Workshops
            .Where(w => w.IsPublished
                && w.Sessions.Any()
                && w.Sessions.Min(s => s.StartDate) >= from);
    }

    public async Task<IReadOnlyList<Workshop>> GetOpenAsync(DateTime from)
    {
        return await OpenWorkshops(from)
            .AsNoTracking()
            .Include(w => w.Sessions.OrderBy(s => s.StartDate))
            .OrderBy(w => w.Sessions.Min(s => s.StartDate))
            .ToListAsync();
    }

    public Task<Workshop?> GetBySlugAsync(string slug)
    {
        return _context.Workshops
            .AsNoTracking()
            .Include(w => w.Sessions.OrderBy(s => s.StartDate))
            .FirstOrDefaultAsync(w => w.IsPublished && w.Slug == slug);
    }

    public async Task<Dictionary<int, int>> GetConfirmedCountsAsync(IEnumerable<int> workshopIds)
    {
        var ids = workshopIds.ToList();

        return await _context.WorkshopRegistrations
            .Where(r => ids.Contains(r.WorkshopId) && r.Status == WorkshopRegistrationStatus.Confirmed)
            .GroupBy(r => r.WorkshopId)
            .Select(g => new { WorkshopId = g.Key, Count = g.Count() })
            .ToDictionaryAsync(x => x.WorkshopId, x => x.Count);
    }

    public Task<bool> HasActiveRegistrationAsync(int workshopId, string email)
    {
        return _context.WorkshopRegistrations.AnyAsync(r =>
            r.WorkshopId == workshopId &&
            r.Email == email &&
            r.Status != WorkshopRegistrationStatus.Cancelled);
    }

    public async Task<WorkshopRegistrationStatus> AddRegistrationAsync(WorkshopRegistration registration, int capacity)
    {
        await using var transaction = await _context.Database.BeginTransactionAsync(IsolationLevel.Serializable);

        var confirmedCount = await _context.WorkshopRegistrations.CountAsync(r =>
            r.WorkshopId == registration.WorkshopId &&
            r.Status == WorkshopRegistrationStatus.Confirmed);

        registration.Status = confirmedCount < capacity
            ? WorkshopRegistrationStatus.Confirmed
            : WorkshopRegistrationStatus.Waitlisted;

        _context.WorkshopRegistrations.Add(registration);
        await _context.SaveChangesAsync();
        await transaction.CommitAsync();

        return registration.Status;
    }
}
