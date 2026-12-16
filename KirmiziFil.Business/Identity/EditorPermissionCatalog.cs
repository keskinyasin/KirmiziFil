using KirmiziFil.Entities;

namespace KirmiziFil.Business.Identity;

/// <summary>Kullanıcılar sayfasındaki izin kutucukları.</summary>
public static class EditorPermissionCatalog
{
    public record Item(EditorPermissions Value, string Name, string Description);

    public static readonly IReadOnlyList<Item> Items = new[]
    {
        new Item(EditorPermissions.Blog, "Blog", "Yazı yazar, onaya gönderir"),
        new Item(EditorPermissions.Workshops, "Atölyeler", "Atölye ekler, onaya gönderir"),
        new Item(EditorPermissions.Events, "Etkinlikler", "Etkinlik ekler, onaya gönderir"),
        new Item(EditorPermissions.Courses, "Kurslar", "Kurs ekler, onaya gönderir"),
        new Item(EditorPermissions.SiteContent, "Sayfa metinleri", "Sitedeki sabit metinleri düzenler"),
        new Item(EditorPermissions.Suggestions, "Dilek ve öneriler", "Gelen mesajları okur ve yanıtlar"),
        new Item(EditorPermissions.Repair, "Tamir başvuruları", "Onarım başvurularını görür, başvuranla iletişime geçer, durumunu günceller"),
        new Item(EditorPermissions.Community, "Topluluk", "Gönüllü ve destekçi üye başvurularını görür, başvuranlarla iletişime geçer"),
        new Item(EditorPermissions.SecondHand, "İkinci el", "Vitrine ürün ekler, fotoğraf yükler, ayırtıldı/satıldı işaretler; bağış başvurularını görür ve yanıtlar"),
        new Item(EditorPermissions.Menu, "Vegan menü", "Menüdeki başlıkları ve yemekleri düzenler, \u201cbugün yok\u201d işaretler, QR kodunu basar"),
        new Item(EditorPermissions.Meetings, "Toplantılar", "Toplantı notlarını ve etkinlik raporlarını yazar, katılımcılara gönderir, görevleri takip eder"),
        new Item(EditorPermissions.CashRead, "Kasa – okuma", "Gelir-gider kayıtlarını, dönem özetlerini ve kasa istatistiklerini görür, Excel indirir"),
        new Item(EditorPermissions.CashWrite, "Kasa – yazma", "Gelir, gider ve bahşiş ekler, açık dönemlerdeki kayıtları düzeltir (okumayı da kapsar)"),
        new Item(EditorPermissions.Analytics, "İstatistikler", "Ziyaret ve tıklama sayılarını görür"),
        new Item(EditorPermissions.ShareEdit, "Paylaşım hazırlama", "Görseldeki yazıları ve sosyal medya metinlerini düzenler, onaya gönderir"),
        new Item(EditorPermissions.SharePublish, "Paylaşım yayınlama", "Onaylanmış görselleri indirir, metinleri kopyalar ve paylaşır")
    };

    /// <summary>Formdan gelen kutucukları tek değere çevirir; tanımsız bitleri atar.</summary>
    public static EditorPermissions Combine(IEnumerable<EditorPermissions>? values)
    {
        var result = EditorPermissions.None;

        foreach (var value in values ?? Enumerable.Empty<EditorPermissions>())
        {
            result |= value;
        }

        return result & EditorPermissionSets.All;
    }

    public static int Count(EditorPermissions permissions) =>
        Items.Count(i => (permissions & i.Value) == i.Value);
}
