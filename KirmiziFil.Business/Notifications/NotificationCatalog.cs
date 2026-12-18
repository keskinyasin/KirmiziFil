using KirmiziFil.Entities;

namespace KirmiziFil.Business.Notifications;

/// <summary>
/// Bildirim türleri: adı, açıklaması, kime gidebileceği (rol ve izne göre) ve varsayılan kanalları.
/// Kişisel veri içeren türler yalnızca o veriyi görme yetkisi olanlara gider.
/// </summary>
public static class NotificationCatalog
{
    public enum Audience
    {
        /// <summary>Yalnızca yöneticiler.</summary>
        Admins,

        /// <summary>Yöneticiler ve "Dilek ve öneriler" izni olan editörler.</summary>
        SuggestionReaders,

        /// <summary>Yöneticiler ve "Tamir başvuruları" izni olan editörler.</summary>
        RepairReaders,

        /// <summary>Yöneticiler ve "Toplantılar" izni olan editörler.</summary>
        MeetingReaders,

        /// <summary>Yöneticiler ve "İkinci el" izni olan editörler.</summary>
        SecondHandReaders,

        /// <summary>Yöneticiler ve "Topluluk" izni olan editörler.</summary>
        CommunityReaders,

        /// <summary>Yöneticiler ve "Blog" izni olan editörler.</summary>
        BlogReaders,

        /// <summary>Kişiye özel (içeriği hazırlayan); herkes tercih edebilir.</summary>
        Personal
    }

    public record Item(NotificationType Type, string Name, string Description, Audience Audience, NotificationChannels Default);

    private const NotificationChannels PanelPush = NotificationChannels.Panel | NotificationChannels.Push;
    private const NotificationChannels All = NotificationChannels.Panel | NotificationChannels.Push | NotificationChannels.Email;

    public static readonly IReadOnlyList<Item> Items = new[]
    {
        new Item(NotificationType.ReviewSubmitted, "Onaya gönderilen içerik",
            "Bir editör blog yazısı, atölye, kurs ya da etkinliği onaya gönderdiğinde", Audience.Admins, PanelPush),
        new Item(NotificationType.ShareSubmitted, "Onaya gönderilen paylaşım",
            "Bir editör sosyal medya paylaşımını onaya gönderdiğinde", Audience.Admins, PanelPush),
        new Item(NotificationType.DecisionDue, "Asgari katılımcı kararı",
            "Bir atölye, kurs ya da etkinlik asgari katılımcıya ulaşmadığında, karar zamanı gelince", Audience.Admins, All),
        new Item(NotificationType.RegistrationNew, "Yeni kayıt",
            "Sitede atölye, kurs ya da etkinliğe yeni kayıt olduğunda (kişisel veri; yalnızca yöneticiler)", Audience.Admins, NotificationChannels.Panel),
        new Item(NotificationType.RegistrationCancelled, "Kayıt iptal edildi",
            "Ziyaretçi \u201cKayıtlarım\u201d sayfasından kaydını iptal ettiğinde ya da rezervasyon ücreti süresinde ödenmediği için kayıt kendiliğinden iptal olduğunda (kişisel veri; yalnızca yöneticiler)", Audience.Admins, NotificationChannels.Panel),
        new Item(NotificationType.SuggestionNew, "Yeni dilek ve öneri",
            "Ziyaretçiler /oneriler sayfasından mesaj gönderdiğinde", Audience.SuggestionReaders, PanelPush),
        new Item(NotificationType.RepairRequestNew, "Yeni Tamir başvurusu",
            "Sitedeki Tamir formundan onarım başvurusu geldiğinde", Audience.RepairReaders, PanelPush),
        new Item(NotificationType.CommunityApplicationNew, "Yeni gönüllü / üye başvurusu",
            "Sitedeki Topluluk sayfasından gönüllü ya da destekçi üye başvurusu geldiğinde", Audience.CommunityReaders, PanelPush),
        new Item(NotificationType.BlogSubmissionNew, "Ziyaretçiden blog yazısı",
            "Sitedeki Blog sayfasından biri yazı gönderdiğinde", Audience.BlogReaders, PanelPush),
        new Item(NotificationType.DonationNew, "Yeni bağış başvurusu",
            "Sitedeki İkinci El sayfasından bağış başvurusu geldiğinde", Audience.SecondHandReaders, PanelPush),
        new Item(NotificationType.MeetingFollowUp, "Durumu belli olmayan toplantı kararı",
            "Toplantıda alınan bir kararın son tarihi geçtiğinde ya da uzun süre \u201cBekliyor\u201dda kaldığında (sorumluysan sana da gelir)", Audience.MeetingReaders, All),
        new Item(NotificationType.ReviewDecided, "İçeriğimin onay sonucu",
            "Onaya gönderdiğin içerik onaylandığında ya da düzeltme istendiğinde", Audience.Personal, All),
        new Item(NotificationType.ShareDecided, "Paylaşımımın onay sonucu",
            "Onaya gönderdiğin paylaşım onaylandığında ya da düzeltme istendiğinde", Audience.Personal, All)
    };

    public static Item Get(NotificationType type) => Items.First(i => i.Type == type);

    /// <summary>Bu tür bu kullanıcıya gidebilir mi (rol ve izne göre)?</summary>
    public static bool AppliesTo(Item item, bool isAdmin, EditorPermissions permissions) => item.Audience switch
    {
        Audience.Admins => isAdmin,
        Audience.SuggestionReaders => isAdmin || (permissions & EditorPermissions.Suggestions) != 0,
        Audience.RepairReaders => isAdmin || (permissions & EditorPermissions.Repair) != 0,
        Audience.MeetingReaders => isAdmin || (permissions & EditorPermissions.Meetings) != 0,
        Audience.SecondHandReaders => isAdmin || (permissions & EditorPermissions.SecondHand) != 0,
        Audience.CommunityReaders => isAdmin || (permissions & EditorPermissions.Community) != 0,
        Audience.BlogReaders => isAdmin || (permissions & EditorPermissions.Blog) != 0,
        _ => true
    };
}
