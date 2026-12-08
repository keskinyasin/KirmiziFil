using KirmiziFil.Entities;

namespace KirmiziFil.DataAccess.Repositories;

public interface IWorkshopRepository
{
    /// <summary>Kaydı hâlâ açık olan (ilk oturumu başlamamış) atölyeler, oturumlarıyla birlikte.</summary>
    Task<IReadOnlyList<Workshop>> GetOpenAsync(DateTime from, WorkshopKind kind = WorkshopKind.Workshop);

    Task<Workshop?> GetBySlugAsync(string slug, WorkshopKind kind = WorkshopKind.Workshop);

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

    /// <summary>kind null ise atölye ve kursların hepsi.</summary>
    Task<List<Workshop>> GetAllForAdminAsync(WorkshopKind? kind = null);

    /// <summary>Düzenlemek için, oturumlarıyla (değişiklik takibi açık).</summary>
    Task<Workshop?> GetByIdAsync(int id);

    Task<bool> SlugExistsAsync(string slug, int? excludeId);

    Task<Dictionary<int, RegistrationCounts>> GetRegistrationCountsAsync(IEnumerable<int> workshopIds);

    Task AddAsync(Workshop workshop);

    Task SaveAsync();

    Task DeleteAsync(Workshop workshop);

    /// <summary>kind null ise atölye ve kursların hepsi.</summary>
    Task<int> CountPendingReviewAsync(WorkshopKind? kind = null);

    // ---- Kayıt yönetimi (panel)

    Task<List<WorkshopRegistration>> GetRegistrationsAsync(int id);

    /// <summary>Düzenlemek için (değişiklik takibi açık).</summary>
    Task<WorkshopRegistration?> GetRegistrationAsync(int id, int registrationId);

    /// <summary>Durumu önceden belirlenmiş kaydı ekler (panelden "kontenjanı aşarak onayla").</summary>
    Task AddRegistrationDirectAsync(WorkshopRegistration registration);

    /// <summary>
    /// Boş yer kadar bekleme listesindekini kayıt sırasıyla onaylar (kontenjan yoksa hepsini).
    /// Sayım ve güncelleme aynı işlem içinde yapılır. Onaylananları döner.
    /// </summary>
    Task<List<WorkshopRegistration>> PromoteWaitlistAsync(int id, int? capacity);

    /// <summary>Asgari katılımcı kuralı olan, iptal edilmemiş, "yine de yap" denmemiş yayındaki kayıtlar.</summary>
    Task<List<Workshop>> GetWithOpenMinimumRuleAsync();

    // ---- Kurslarda ders ders yoklama

    /// <summary>Kursun tüm derslerine ait yoklama kayıtları.</summary>
    Task<List<SessionAttendance>> GetSessionAttendanceAsync(int workshopId);

    /// <summary>Yoklamayı işaretler; attended null ise işareti kaldırır.</summary>
    Task SetSessionAttendanceAsync(int sessionId, int registrationId, bool? attended);
}
