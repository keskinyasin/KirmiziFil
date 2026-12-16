using KirmiziFil.Entities;
using Microsoft.EntityFrameworkCore;

namespace KirmiziFil.DataAccess.Repositories;

public interface ISecondHandRepository
{
    /// <summary>Sitede görünenler: satışta, ayırtılmış ve "since"ten sonra satılmış ürünler.</summary>
    Task<List<SecondHandItem>> GetVisibleAsync(DateTime soldSince);

    Task<List<SecondHandItem>> GetAllAsync();

    Task<SecondHandItem?> GetAsync(int id);

    Task<List<string>> GetCategoriesAsync();

    void Add(SecondHandItem item);

    void Remove(SecondHandItem item);

    Task<List<SecondHandDonation>> GetDonationsAsync(DonationStatus? status);

    Task<SecondHandDonation?> GetDonationAsync(int id);

    Task<Dictionary<DonationStatus, int>> CountDonationsAsync();

    void Add(SecondHandDonation donation);

    void Remove(SecondHandDonation donation);

    Task SaveAsync();
}

public class SecondHandRepository : ISecondHandRepository
{
    private readonly AppDbContext _context;

    public SecondHandRepository(AppDbContext context)
    {
        _context = context;
    }

    public Task<List<SecondHandItem>> GetVisibleAsync(DateTime soldSince)
    {
        return _context.SecondHandItems.AsNoTracking()
            .Where(i => i.Status == SecondHandStatus.Available || i.Status == SecondHandStatus.Reserved
                || (i.Status == SecondHandStatus.Sold && i.SoldAt >= soldSince))
            .OrderBy(i => i.Status == SecondHandStatus.Sold)
            .ThenByDescending(i => i.CreatedAt)
            .ToListAsync();
    }

    public Task<List<SecondHandItem>> GetAllAsync()
    {
        return _context.SecondHandItems.AsNoTracking().OrderByDescending(i => i.CreatedAt).ToListAsync();
    }

    public Task<SecondHandItem?> GetAsync(int id) => _context.SecondHandItems.FirstOrDefaultAsync(i => i.Id == id);

    public Task<List<string>> GetCategoriesAsync()
    {
        return _context.SecondHandItems.AsNoTracking().Select(i => i.Category).Distinct().ToListAsync();
    }

    public void Add(SecondHandItem item) => _context.SecondHandItems.Add(item);

    public void Remove(SecondHandItem item) => _context.SecondHandItems.Remove(item);

    public Task<List<SecondHandDonation>> GetDonationsAsync(DonationStatus? status)
    {
        return _context.SecondHandDonations.AsNoTracking()
            .Where(d => status == null || d.Status == status)
            .OrderByDescending(d => d.CreatedAt)
            .ToListAsync();
    }

    public Task<SecondHandDonation?> GetDonationAsync(int id) => _context.SecondHandDonations.FirstOrDefaultAsync(d => d.Id == id);

    public async Task<Dictionary<DonationStatus, int>> CountDonationsAsync()
    {
        return await _context.SecondHandDonations.AsNoTracking()
            .GroupBy(d => d.Status)
            .Select(g => new { g.Key, Count = g.Count() })
            .ToDictionaryAsync(x => x.Key, x => x.Count);
    }

    public void Add(SecondHandDonation donation) => _context.SecondHandDonations.Add(donation);

    public void Remove(SecondHandDonation donation) => _context.SecondHandDonations.Remove(donation);

    public Task SaveAsync() => _context.SaveChangesAsync();
}
