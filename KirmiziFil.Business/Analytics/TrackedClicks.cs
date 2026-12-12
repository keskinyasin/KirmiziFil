namespace KirmiziFil.Business.Analytics;

/// <summary>
/// Sitede data-track="…" ile işaretlenmiş öğelerin panelde görünecek adları.
/// Yeni bir butonu saymak için view'da data-track="ad" ekle ve buraya bir satır yaz.
/// </summary>
public static class TrackedClicks
{
    private static readonly Dictionary<string, string> Labels = new()
    {
        ["hero-primary"] = "Ana sayfa – hero birinci buton",
        ["hero-secondary"] = "Ana sayfa – hero ikinci buton",
        ["home-card-repair"] = "Ana sayfa – Tamir kartı",
        ["home-card-secondhand"] = "Ana sayfa – İkinci El kartı",
        ["home-card-workshop"] = "Ana sayfa – Atölye kartı",
        ["home-card-cafe"] = "Ana sayfa – Vegan Food kartı",
        ["community-primary"] = "Topluluğa Katıl – Gönüllü Ol",
        ["community-secondary"] = "Topluluğa Katıl – Üye Ol",
        ["nav-community"] = "Menü – Topluluğa Katıl",
        ["page-hero-primary"] = "Sayfa başlığı – birinci buton",
        ["page-hero-secondary"] = "Sayfa başlığı – ikinci buton",
        ["newsletter-submit"] = "Bülten – Kaydol",
        ["prompt-accept"] = "Mobil davet – Üye Ol",
        ["prompt-dismiss"] = "Mobil davet – Şimdi Değil",
        ["workshop-register"] = "Atölye – Kayıt Ol",
        ["course-register"] = "Kurs – Kayıt Ol",
        ["event-register"] = "Etkinlik – Kayıt / Katılım",
        ["repair-submit"] = "Tamir – Başvuruyu Gönder",
        ["suggestion-submit"] = "Dilek ve Öneri – Gönder",
        ["social-instagram"] = "Footer – Instagram",
        ["social-facebook"] = "Footer – Facebook",
        ["social-x"] = "Footer – X",
        ["footer-email"] = "Footer – E-posta",
        ["footer-phone"] = "Footer – Telefon"
    };

    public static string LabelFor(string name) => Labels.GetValueOrDefault(name, name);
}
