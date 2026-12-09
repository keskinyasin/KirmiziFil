using KirmiziFil.Dto;
using KirmiziFil.Entities;

namespace KirmiziFil.Business.Notifications;

/// <summary>
/// Bildirim merkezi: olayı rol ve izinlere göre doğru kişilere, her birinin seçtiği kanallardan
/// (panel zili, telefon/bilgisayar bildirimi, e-posta) iletir. Hata olursa sessizce geçer; işlemi bozmaz.
/// </summary>
public interface INotificationCenter
{
    Task NotifyAsync(NotificationRequest request);

    Task<int> CountUnreadAsync(int userId);

    Task<IReadOnlyList<AppNotificationDto>> GetLatestAsync(int userId, int count = 100);

    /// <summary>Okundu işaretler ve açılacak adresi döner (bulunamazsa null).</summary>
    Task<string?> OpenAsync(int userId, int id);

    Task MarkAllReadAsync(int userId);

    /// <summary>Kullanıcının rolüne ve izinlerine uyan türler ve seçtiği kanallar.</summary>
    Task<IReadOnlyList<NotificationPreferenceDto>> GetPreferencesAsync(int userId);

    Task SavePreferencesAsync(int userId, IReadOnlyDictionary<NotificationType, NotificationChannels> channels);

    /// <summary>90 günden eski bildirimleri siler.</summary>
    Task<int> CleanupAsync();
}
