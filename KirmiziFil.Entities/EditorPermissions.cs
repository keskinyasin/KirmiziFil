namespace KirmiziFil.Entities;

/// <summary>
/// Editörün panelde neleri yapabileceği. Yöneticiler her şeyi yapar; bu ayar yalnızca editörler içindir.
/// </summary>
[Flags]
public enum EditorPermissions
{
    None = 0,
    Blog = 1,
    Workshops = 2,
    Events = 4,
    SiteContent = 8,
    Suggestions = 16,
    Analytics = 32,

    /// <summary>Paylaşım görsellerindeki yazıları ve sosyal medya metinlerini düzenleyip onaya gönderir.</summary>
    ShareEdit = 64,

    /// <summary>Onaylanmış paylaşım görsellerini indirir, metinleri kopyalar, paylaşım butonlarını kullanır.</summary>
    SharePublish = 128,

    Courses = 256,

    /// <summary>Repair başvurularını görür ve durumunu günceller (kişisel veri içerir).</summary>
    Repair = 512,

    /// <summary>Kafedeki vegan menüyü düzenler (başlıklar, yemekler, fiyatlar, "bugün yok").</summary>
    Menu = 1024,

    /// <summary>Toplantı notlarını yazar, katılımcılara gönderir, görevleri takip eder.</summary>
    Meetings = 2048,

    /// <summary>Kasa: gelir-gider kayıtlarını, dönem özetlerini ve kasa istatistiklerini görür, Excel indirir.</summary>
    CashRead = 4096,

    /// <summary>Kasa: gelir, gider ve bahşiş ekler, düzeltir (açık dönemlerde). Okumayı da kapsar.</summary>
    CashWrite = 8192,

    /// <summary>İkinci el vitrinini düzenler (ürün, fotoğraf, ayırtıldı/satıldı) ve bağış başvurularını görür (kişisel veri içerir).</summary>
    SecondHand = 16384,

    /// <summary>Gönüllü ve destekçi üye başvurularını görür, yanıtlar (kişisel veri içerir).</summary>
    Community = 32768
}

public static class EditorPermissionSets
{
    /// <summary>Yeni editörlerin ve bu özellikten önce eklenmiş editörlerin izinleri (önceki davranış).</summary>
    public const EditorPermissions Default =
        EditorPermissions.Blog | EditorPermissions.Workshops | EditorPermissions.Events |
        EditorPermissions.SiteContent | EditorPermissions.Suggestions | EditorPermissions.Analytics;

    public const EditorPermissions All =
        Default | EditorPermissions.Courses | EditorPermissions.Repair | EditorPermissions.ShareEdit | EditorPermissions.SharePublish
        | EditorPermissions.Menu | EditorPermissions.Meetings | EditorPermissions.CashRead | EditorPermissions.CashWrite | EditorPermissions.SecondHand | EditorPermissions.Community;

    /// <summary>Kasayı görebilenler (okuma ya da yazma izni).</summary>
    public const EditorPermissions Cash = EditorPermissions.CashRead | EditorPermissions.CashWrite;
}
