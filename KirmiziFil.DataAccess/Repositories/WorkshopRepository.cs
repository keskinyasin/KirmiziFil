using System.Data;
using KirmiziFil.DataAccess;
using KirmiziFil.Entities;
using Microsoft.EntityFrameworkCore;

namespace KirmiziFil.DataAccess.Repositories;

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
            .Where(r => ids.Contains(r.WorkshopId) && r.Status == RegistrationStatus.Confirmed)
            .GroupBy(r => r.WorkshopId)
            .Select(g => new { WorkshopId = g.Key, Count = g.Count() })
            .ToDictionaryAsync(x => x.WorkshopId, x => x.Count);
    }

    public Task<bool> HasActiveRegistrationAsync(int workshopId, string email)
    {
        return _context.WorkshopRegistrations.AnyAsync(r =>
            r.WorkshopId == workshopId &&
            r.Email == email &&
            r.Status != RegistrationStatus.Cancelled);
    }

    public async Task<RegistrationStatus> AddRegistrationAsync(WorkshopRegistration registration, int? capacity)
    {
        await using var transaction = await _context.Database.BeginTransactionAsync(IsolationLevel.Serializable);

        var confirmedCount = await _context.WorkshopRegistrations.CountAsync(r =>
            r.WorkshopId == registration.WorkshopId &&
            r.Status == RegistrationStatus.Confirmed);

        // Kontenjan yoksa (sınırsız) herkes onaylı.
        registration.Status = capacity is null || confirmedCount < capacity
            ? RegistrationStatus.Confirmed
            : RegistrationStatus.Waitlisted;

        _context.WorkshopRegistrations.Add(registration);
        await _context.SaveChangesAsync();
        await transaction.CommitAsync();

        return registration.Status;
    }

    public Task<List<Workshop>> GetAllForAdminAsync()
    {
        return _context.Workshops
            .AsNoTracking()
            .Include(w => w.Sessions.OrderBy(s => s.StartDate))
            .OrderByDescending(w => w.Sessions.Max(s => (DateTime?)s.StartDate) ?? w.CreatedAt)
            .ToListAsync();
    }

    public Task<Workshop?> GetByIdAsync(int id)
    {
        return _context.Workshops
            .Include(w => w.Sessions)
            .FirstOrDefaultAsync(w => w.Id == id);
    }

    public Task<bool> SlugExistsAsync(string slug, int? excludeId)
    {
        return _context.Workshops.AnyAsync(w => w.Slug == slug && (excludeId == null || w.Id != excludeId));
    }

    public async Task<Dictionary<int, RegistrationCounts>> GetRegistrationCountsAsync(IEnumerable<int> workshopIds)
    {
        var ids = workshopIds.ToList();

        var rows = await _context.WorkshopRegistrations
            .Where(r => ids.Contains(r.WorkshopId) && r.Status != RegistrationStatus.Cancelled)
            .GroupBy(r => new { r.WorkshopId, r.Status })
            .Select(g => new { g.Key.WorkshopId, g.Key.Status, Count = g.Count() })
            .ToListAsync();

        return rows
            .GroupBy(r => r.WorkshopId)
            .ToDictionary(
                g => g.Key,
                g => new RegistrationCounts(
                    g.Where(r => r.Status == RegistrationStatus.Confirmed).Sum(r => r.Count),
                    g.Where(r => r.Status == RegistrationStatus.Waitlisted).Sum(r => r.Count)));
    }

    public async Task AddAsync(Workshop workshop)
    {
        _context.Workshops.Add(workshop);
        await _context.SaveChangesAsync();
    }

    public Task SaveAsync()
    {
        return _context.SaveChangesAsync();
    }

    public async Task DeleteAsync(Workshop workshop)
    {
        _context.Workshops.Remove(workshop);
        await _context.SaveChangesAsync();
    }

    public Task<int> CountPendingReviewAsync()
    {
        return _context.Workshops.CountAsync(w => !w.IsPublished && w.ReviewStatus == ContentReviewStatus.PendingReview);
    }
}
