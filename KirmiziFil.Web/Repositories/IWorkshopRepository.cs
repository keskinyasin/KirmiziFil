using KirmiziFil.Web.Entities;

namespace KirmiziFil.Web.Repositories;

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
    Task<WorkshopRegistrationStatus> AddRegistrationAsync(WorkshopRegistration registration, int capacity);
}
