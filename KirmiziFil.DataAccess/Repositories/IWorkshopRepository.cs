using KirmiziFil.Entities;

namespace KirmiziFil.DataAccess.Repositories;

public interface IWorkshopRepository
{
    /// <summary>Kaydı hâlâ açık olan (ilk oturumu başlamamış) atölyeler, oturumlarıyla birlikte.</summary>
    Task<IReadOnlyList<Workshop>> GetOpenAsync(DateTime from);

    Task<Workshop?> GetBySlugAsync(string slug);

    /// <summary>Atölye Id → onaylı kayıt sayısı</summary>
    Task<Dictionary<int, int>> GetConfirmedCountsAsync(IEnumerable<int> workshopIds);

    Task<bool> HasActiveRegistrationAsync(int workshopId, string email);

    /// <summary>
    /// Kaydı kontenjana göre "Onaylı" ya da "Bekleme listesi" olarak ekler.
    /// Sayım ve ekleme aynı işlem (transaction) içinde yapılır; aynı anda gelen
    /// iki kayıt kontenjanı aşamaz.
    /// </summary>
    Task<RegistrationStatus> AddRegistrationAsync(WorkshopRegistration registration, int? capacity);

    // ---- Yönetim paneli (taslaklar dahil)

    Task<List<Workshop>> GetAllForAdminAsync();

    /// <summary>Düzenlemek için, oturumlarıyla (değişiklik takibi açık).</summary>
    Task<Workshop?> GetByIdAsync(int id);

    Task<bool> SlugExistsAsync(string slug, int? excludeId);

    Task<Dictionary<int, RegistrationCounts>> GetRegistrationCountsAsync(IEnumerable<int> workshopIds);

    Task AddAsync(Workshop workshop);

    Task SaveAsync();

    Task DeleteAsync(Workshop workshop);

    Task<int> CountPendingReviewAsync();
}
