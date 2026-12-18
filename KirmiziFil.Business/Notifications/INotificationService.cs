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

    /// <summary>Tek kayıt iptal edildi: panelden (byVisitor false) ya da ziyaretçinin kendisi "Kayıtlarım"dan.</summary>
    Task RegistrationCancelledAsync(ActivityInfo activity, IRegistration registration, bool byVisitor);

    /// <summary>Hatırlatma (bildirime izin vermemiş ya da bildirimi ulaşmamış ziyaretçiye). activity.StartsAt: o buluşmanın saati.</summary>
    Task<bool> ReminderAsync(ActivityInfo activity, IRegistration registration, string subject, string intro);

    /// <summary>"Kayıtlarım" için 6 haneli doğrulama kodu.</summary>
    Task<bool> VisitorCodeAsync(string email, string code);

    /// <summary>Panel kullanıcısına bildirim e-postası (bildirim merkezinin e-posta kanalı).</summary>
    Task<bool> PanelAsync(string to, string? toName, string subject, string body, string path);

    /// <summary>Toplantı notunu katılımcıya gönderir. panelPath yalnızca panel kullanıcılarına (null: bağlantı yok).</summary>
    Task<bool> MeetingNotesAsync(string to, string? toName, string subject, string intro, string notes, string? panelPath);

    /// <summary>Düzenleyene kişiye özel gizli bağlantı (kayıt listesi, mesaj, yoklama).</summary>
    Task<bool> OrganizerInviteAsync(ActivityInfo activity, string to, string toName, string url, DateTime expiresAt);

    /// <summary>Düzenleyenin bir katılımcıya mesajı; yanıtlar düzenleyenin e-postasına gider. english: katılımcı İngilizce kayıt olduysa.</summary>
    Task<bool> OrganizerMessageAsync(ActivityInfo activity, string to, string toName, string organizerName, string organizerEmail,
        string subject, string message, bool english = false);

    /// <summary>Rezervasyon ücreti alındı ("Ödendi" işaretlendi): yerin kesin.</summary>
    Task<bool> PaymentConfirmedAsync(ActivityInfo activity, IRegistration registration);

    /// <summary>Rezervasyon ücreti süresinde gelmedi, kayıt iptal edildi.</summary>
    Task<bool> PaymentExpiredAsync(ActivityInfo activity, IRegistration registration);

    /// <summary>Ziyaretçiye: blog yazın bize ulaştı.</summary>
    Task<bool> BlogSubmissionReceivedAsync(string to, string name, string title, bool english);

    /// <summary>Ziyaretçiye: gönderdiğin yazı yayında (publishAt ileri bir tarihse o gün yayına girecek).</summary>
    Task<bool> BlogSubmissionPublishedAsync(string to, string name, string title, string path, DateTime publishAt, bool english);

    /// <summary>Yöneticilere: asgari katılımcıya ulaşılmadı, karar zamanı geldi.</summary>
    Task DecisionDueAsync(ActivityInfo activity, int confirmed, int minimum, IEnumerable<string> adminEmails);
}
