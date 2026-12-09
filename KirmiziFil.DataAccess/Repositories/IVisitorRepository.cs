using KirmiziFil.Entities;

namespace KirmiziFil.DataAccess.Repositories;

/// <summary>Ziyaretçi tarafı: hatırlatma cihazları, hatırlatma kayıtları ve "Kayıtlarım".</summary>
public interface IVisitorRepository
{
    Task<VisitorDevice?> GetDeviceAsync(string endpoint);

    Task AddDeviceAsync(VisitorDevice device);

    Task DeleteDeviceAsync(VisitorDevice device);

    Task SaveAsync();

    /// <summary>Bu kayda bildirim gidecek cihazlar: e-postası doğrulanmış ya da kayda bağlanmış olanlar.</summary>
    Task<List<VisitorDevice>> GetDevicesForAsync(bool isEvent, int activityId, string email);

    /// <summary>Bir oturumu [from, to] aralığında başlayan yayındaki atölye/kurslar (oturumlar ve onaylı kayıtlarla).</summary>
    Task<List<Workshop>> GetWorkshopsStartingAsync(DateTime from, DateTime to);

    /// <summary>[from, to] aralığında başlayan yayındaki etkinlikler (onaylı kayıtlarla).</summary>
    Task<List<Event>> GetEventsStartingAsync(DateTime from, DateTime to);

    /// <summary>Gönderilmiş hatırlatmalar: "kayıtId|oturumId|tür".</summary>
    Task<HashSet<string>> GetSentRemindersAsync(bool isEvent, IEnumerable<int> registrationIds);

    /// <summary>Hatırlatmayı kaydeder; aynısı zaten varsa false.</summary>
    Task<bool> TryAddReminderLogAsync(ReminderLog log);

    Task<List<WorkshopRegistration>> GetWorkshopRegistrationsAsync(string email);

    Task<List<EventRegistration>> GetEventRegistrationsAsync(string email);
}
