namespace KirmiziFil.Entities;

/// <summary>Panel kullanıcısına giden bir bildirim (zil listesinde görünür).</summary>
public class AppNotification
{
    public int Id { get; set; }

    public int UserId { get; set; }

    public NotificationType Type { get; set; }

    public string Title { get; set; } = "";

    public string Body { get; set; } = "";

    /// <summary>Tıklanınca açılacak panel adresi, örn. "/admin/onay/kurslar/12".</summary>
    public string Url { get; set; } = "/admin";

    public DateTime CreatedAt { get; set; }

    public DateTime? ReadAt { get; set; }
}

/// <summary>Kullanıcının bir bildirim türünü hangi kanallardan almak istediği.</summary>
public class NotificationPreference
{
    public int Id { get; set; }

    public int UserId { get; set; }

    public NotificationType Type { get; set; }

    public NotificationChannels Channels { get; set; }
}

public enum NotificationType
{
    /// <summary>Editör bir içeriği onaya gönderdi (yöneticilere).</summary>
    ReviewSubmitted,

    /// <summary>İçeriğin onaylandı ya da düzeltme istendi (editöre).</summary>
    ReviewDecided,

    /// <summary>Editör bir paylaşımı onaya gönderdi (yöneticilere).</summary>
    ShareSubmitted,

    /// <summary>Paylaşımın onaylandı ya da düzeltme istendi (editöre).</summary>
    ShareDecided,

    /// <summary>Sitede yeni kayıt (atölye, kurs, etkinlik) — kişisel veri, yalnızca yöneticilere.</summary>
    RegistrationNew,

    /// <summary>Asgari katılımcıya ulaşılmadı, karar zamanı geldi (yöneticilere).</summary>
    DecisionDue,

    /// <summary>Yeni dilek ve öneri (yöneticiler ve izni olan editörler).</summary>
    SuggestionNew,

    /// <summary>Yeni Repair başvurusu (yöneticiler ve "Repair başvuruları" izni olan editörler).</summary>
    RepairRequestNew,

    /// <summary>Ziyaretçi "Kayıtlarım"dan kaydını iptal etti (yöneticilere).</summary>
    RegistrationCancelled,

    /// <summary>Toplantı kararının durumu belli değil (yöneticiler, Toplantılar izni olan editörler ve sorumlu).</summary>
    MeetingFollowUp,

    /// <summary>İkinci el bağış başvurusu (yöneticiler ve "İkinci el" izni olan editörler).</summary>
    DonationNew,

    /// <summary>Gönüllü ya da destekçi üye başvurusu (yöneticiler ve "Topluluk" izni olan editörler).</summary>
    CommunityApplicationNew,

    /// <summary>Ziyaretçi blog yazısı gönderdi (yöneticiler ve "Blog" izni olan editörler).</summary>
    BlogSubmissionNew
}

[Flags]
public enum NotificationChannels
{
    None = 0,

    /// <summary>Paneldeki zil ve bildirim listesi.</summary>
    Panel = 1,

    /// <summary>Telefon/bilgisayar anlık bildirimi.</summary>
    Push = 2,

    Email = 4
}
