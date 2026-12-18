using KirmiziFil.Dto;
using KirmiziFil.Entities;

namespace KirmiziFil.Business.Notifications;

/// <summary>Sık kullanılan bildirimlerin metinleri tek yerde.</summary>
public static class NotificationRequests
{
    /// <summary>Sitede yeni kayıt (yalnızca yöneticilere; kişisel veri).</summary>
    public static NotificationRequest NewRegistration(ActivityInfo activity, IRegistration registration)
    {
        var noun = activity.Noun.Length == 0 ? "" : char.ToUpper(activity.Noun[0], new System.Globalization.CultureInfo("tr-TR")) + activity.Noun[1..];
        var waitlisted = registration.Status == RegistrationStatus.Waitlisted ? " (bekleme listesi)" : "";

        return new NotificationRequest(
            NotificationType.RegistrationNew,
            $"Yeni kayıt · {noun}",
            $"{registration.FullName}{waitlisted} → {activity.Title}",
            $"/admin/{activity.AdminSlug}/{activity.Id}/kayitlar",
            $"reg-{activity.AdminSlug}-{activity.Id}");
    }

    public static NotificationRequest RegistrationCancelledByVisitor(ActivityInfo activity, IRegistration registration, int promoted)
    {
        var promotedText = promoted > 0 ? $" · bekleme listesinden {promoted} kişi alındı" : "";

        return new NotificationRequest(
            NotificationType.RegistrationCancelled,
            "Kayıt iptal edildi",
            $"{registration.FullName} → {activity.Title}{promotedText}",
            $"/admin/{activity.AdminSlug}/{activity.Id}/kayitlar",
            $"reg-{activity.AdminSlug}-{activity.Id}");
    }

    /// <summary>Rezervasyon ücreti süresinde ödenmedi, kayıt kendiliğinden iptal edildi (aynı türde: kayıt iptali).</summary>
    public static NotificationRequest RegistrationCancelledForPayment(ActivityInfo activity, IRegistration registration, int promoted)
    {
        var promotedText = promoted > 0 ? $" · bekleme listesinden {promoted} kişi alındı" : "";

        return new NotificationRequest(
            NotificationType.RegistrationCancelled,
            "Ödeme gelmedi, kayıt iptal edildi",
            $"{registration.FullName} → {activity.Title}{promotedText}",
            $"/admin/{activity.AdminSlug}/{activity.Id}/kayitlar",
            $"reg-{activity.AdminSlug}-{activity.Id}");
    }

    public static NotificationRequest NewRepairRequest(int id, string fullName, string itemName, string category, string? eventTitle)
    {
        var when = eventTitle is null ? "" : $" · {eventTitle}";

        return new NotificationRequest(
            NotificationType.RepairRequestNew,
            "Yeni Tamir başvurusu",
            $"{fullName.Trim()}: {itemName.Trim()} ({category}){when}",
            $"/admin/tamir/{id}",
            "repair");
    }

    public static NotificationRequest NewCommunityApplication(int id, string fullName, string kind, string? detail)
    {
        return new NotificationRequest(
            NotificationType.CommunityApplicationNew,
            $"Yeni başvuru · {kind}",
            string.IsNullOrWhiteSpace(detail) ? fullName.Trim() : $"{fullName.Trim()}: {detail}",
            $"/admin/topluluk/{id}",
            "community");
    }

    public static NotificationRequest NewDonation(int id, string fullName, string itemKind, string description)
    {
        var text = description.Trim().Replace("\r", " ").Replace("\n", " ");
        text = text.Length <= 100 ? text : text[..97] + "…";

        return new NotificationRequest(
            NotificationType.DonationNew,
            "Yeni bağış başvurusu",
            $"{fullName.Trim()}: {itemKind} · {text}",
            $"/admin/ikinci-el/bagislar/{id}",
            "donation");
    }

    public static NotificationRequest NewBlogSubmission(int id, string name, string title) => new(
        NotificationType.BlogSubmissionNew,
        "Ziyaretçiden blog yazısı",
        $"{name.Trim()}: {title.Trim()}",
        $"/admin/blog/gelen/{id}",
        "blog-submission");

    public static NotificationRequest NewSuggestion(int id, string? name, string message)
    {
        var text = message.Trim().Replace("\r", " ").Replace("\n", " ");
        text = text.Length <= 120 ? text : text[..117] + "…";

        return new NotificationRequest(
            NotificationType.SuggestionNew,
            "Yeni dilek ve öneri",
            string.IsNullOrWhiteSpace(name) ? text : $"{name.Trim()}: {text}",
            $"/admin/oneriler/{id}",
            "suggestion");
    }
}
