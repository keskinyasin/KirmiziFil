using KirmiziFil.Entities;

namespace KirmiziFil.DataAccess.Repositories;

public interface IShareDraftRepository
{
    Task<ShareDraft?> GetAsync(ShareTarget target, int itemId);

    Task AddAsync(ShareDraft draft);

    Task SaveAsync();

    Task DeleteAsync(ShareDraft draft);

    /// <summary>Onay bekleyenler, en eski önce.</summary>
    Task<List<ShareDraft>> GetPendingAsync();

    Task<int> CountPendingAsync();
}
