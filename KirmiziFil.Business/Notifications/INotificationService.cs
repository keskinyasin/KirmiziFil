using KirmiziFil.Entities;

namespace KirmiziFil.Business.Notifications;

/// <summary>
/// Kayıtla ilgili bilgilendirme e-postaları. Gönderim hatası işlemi asla bozmaz; yalnızca günlüğe yazılır.
/// E-postası olmayan (elle eklenmiş) kayıtlar atlanır.
/// </summary>
public interface INotificationService
{
    /// <summary>"Kaydın alındı" ya da "Bekleme listesindesin".</summary>
    Task RegistrationCreatedAsync(ActivityInfo activity, IRegistration registration);

    /// <summary>"Yer açıldı, kaydın onaylandı".</summary>
    Task PromotedAsync(ActivityInfo activity, IEnumerable<IRegistration> registrations);

    /// <summary>Atölye/etkinlik iptal edildi. Gönderilen e-posta sayısını döner.</summary>
    Task<int> ActivityCancelledAsync(ActivityInfo activity, IEnumerable<IRegistration> registrations, string message);

    /// <summary>Panel kullanıcısına bildirim e-postası (bildirim merkezinin e-posta kanalı).</summary>
    Task<bool> PanelAsync(string to, string? toName, string subject, string body, string path);

    /// <summary>Yöneticilere: asgari katılımcıya ulaşılmadı, karar zamanı geldi.</summary>
    Task DecisionDueAsync(ActivityInfo activity, int confirmed, int minimum, IEnumerable<string> adminEmails);
}
