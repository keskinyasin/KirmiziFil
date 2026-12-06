using KirmiziFil.Entities;

namespace KirmiziFil.DataAccess.Repositories;

public interface IEventRepository
{
    Task<IReadOnlyList<Event>> GetUpcomingAsync(DateTime from, int count, string? category = null);

    Task<bool> IsUpcomingInCategoryAsync(int id, DateTime from, string category);

    Task<Event?> GetBySlugAsync(string slug);

    /// <summary>Etkinlik Id → onaylı kayıt sayısı</summary>
    Task<Dictionary<int, int>> GetConfirmedCountsAsync(IEnumerable<int> eventIds);

    Task<bool> HasActiveRegistrationAsync(int eventId, string email);

    /// <summary>
    /// Kaydı ekler. Kontenjan verilmişse sayım ve ekleme aynı işlem içinde yapılır;
    /// kontenjan doluysa kayıt bekleme listesine alınır. Kontenjan yoksa kayıt onaylıdır.
    /// </summary>
    Task<RegistrationStatus> AddRegistrationAsync(EventRegistration registration, int? capacity);

    // ---- Yönetim paneli (taslaklar dahil)

    Task<List<Event>> GetAllForAdminAsync();

    /// <summary>Düzenlemek için (değişiklik takibi açık).</summary>
    Task<Event?> GetByIdAsync(int id);

    Task<bool> SlugExistsAsync(string slug, int? excludeId);

    /// <summary>Taslaklar dahil kullanılmış kategoriler.</summary>
    Task<List<string>> GetAllCategoriesAsync();

    Task<Dictionary<int, RegistrationCounts>> GetRegistrationCountsAsync(IEnumerable<int> eventIds);

    Task AddAsync(Event item);

    Task SaveAsync();

    Task DeleteAsync(Event item);

    Task<int> CountPendingReviewAsync();
}
