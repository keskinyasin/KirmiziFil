using KirmiziFil.Entities;
using Microsoft.EntityFrameworkCore;

namespace KirmiziFil.DataAccess.Repositories;

public class ShareDraftRepository : IShareDraftRepository
{
    private readonly AppDbContext _context;

    public ShareDraftRepository(AppDbContext context)
    {
        _context = context;
    }

    public Task<ShareDraft?> GetAsync(ShareTarget target, int itemId)
    {
        return _context.ShareDrafts.FirstOrDefaultAsync(d => d.Target == target && d.ItemId == itemId);
    }

    public async Task AddAsync(ShareDraft draft)
    {
        _context.ShareDrafts.Add(draft);
        await _context.SaveChangesAsync();
    }

    public async Task SaveAsync()
    {
        await _context.SaveChangesAsync();
    }

    public async Task DeleteAsync(ShareDraft draft)
    {
        _context.ShareDrafts.Remove(draft);
        await _context.SaveChangesAsync();
    }

    public Task<List<ShareDraft>> GetPendingAsync()
    {
        return _context.ShareDrafts
            .AsNoTracking()
            .Where(d => d.Status == ShareDraftStatus.PendingReview)
            .OrderBy(d => d.SubmittedAt)
            .ToListAsync();
    }

    public Task<int> CountPendingAsync()
    {
        return _context.ShareDrafts.CountAsync(d => d.Status == ShareDraftStatus.PendingReview);
    }
}
