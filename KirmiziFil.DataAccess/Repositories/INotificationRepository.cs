using KirmiziFil.Entities;

namespace KirmiziFil.DataAccess.Repositories;

public interface INotificationRepository
{
    Task AddRangeAsync(IEnumerable<AppNotification> notifications);

    Task<int> CountUnreadAsync(int userId);

    /// <summary>En yeni önce.</summary>
    Task<List<AppNotification>> GetLatestAsync(int userId, int count);

    /// <summary>Okundu işaretler ve döner (başkasınınsa null).</summary>
    Task<AppNotification?> MarkReadAsync(int userId, int id);

    Task MarkAllReadAsync(int userId);

    /// <summary>Verilen tarihten eski bildirimleri siler; silinen sayısını döner.</summary>
    Task<int> DeleteOlderThanAsync(DateTime before);

    Task<List<NotificationPreference>> GetPreferencesAsync(IEnumerable<int> userIds);

    /// <summary>Kullanıcının tercihlerini verilenlerle değiştirir.</summary>
    Task SavePreferencesAsync(int userId, IReadOnlyDictionary<NotificationType, NotificationChannels> channels);
}
