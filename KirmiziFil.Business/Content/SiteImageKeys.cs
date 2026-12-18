using KirmiziFil.Dto;

namespace KirmiziFil.Business.Content;

/// <summary>Panelde (Görseller) değiştirilebilen site görselleri. Sıralama, paneldeki sıralamadır.</summary>
public static class SiteImageKeys
{
    public const string Logo = "logo";
    public const string Icon = "icon";
    public const string Share = "share";
    public const string HomeHero = "home.hero";

    /// <summary>Sayfa başlığı görselinin anahtarı: adresin ilk parçası, örn. "/tamir" → "hero.tamir".</summary>
    public static string Hero(string segment) => "hero." + segment;

    public static readonly IReadOnlyList<SiteImageDefinition> All = new SiteImageDefinition[]
    {
        // ---- Logo ve simgeler
        new(Logo, "Logo ve simgeler", "Logo simgesi",
            "Üst menüde “Kırmızı Fil” yazısının yanındaki fil; alt bilgide, panelde ve süslemelerde de kullanılır. Kare, arka planı şeffaf PNG en iyisi.",
            null, SiteImageKind.Logo),
        new(Icon, "Logo ve simgeler", "Site simgesi",
            "Tarayıcı sekmesindeki küçük simge ve telefonda “ana ekrana ekle” simgesi. Kare bir görsel yükle (en az 512×512); küçük boyutlar kendiliğinden üretilir.",
            "/icons/icon-512.png", SiteImageKind.Icon),
        new(Share, "Logo ve simgeler", "Paylaşım görseli",
            "Site bağlantısı WhatsApp, Instagram ya da Facebook'ta paylaşılınca çıkan görsel (kendi görseli olan atölye, etkinlik ve blog yazıları hariç). Yatay, 1200×630 önerilir.",
            "/images/hero/elephant.png"),

        // ---- Ana sayfa
        new(HomeHero, "Ana sayfa", "Büyük görsel",
            "Ana sayfanın üstündeki büyük görsel.", "/images/hero/elephant.png"),
        new("home.card.repair", "Ana sayfa", "Tamir kartı", "Kartın üstünde görünür; boşsa kart yalnızca yazıyla görünür. Yatay fotoğraf önerilir.", null),
        new("home.card.workshop", "Ana sayfa", "Atölye kartı", "Kartın üstünde görünür; boşsa kart yalnızca yazıyla görünür.", null),
        new("home.card.course", "Ana sayfa", "Kurs kartı", "Kartın üstünde görünür; boşsa kart yalnızca yazıyla görünür.", null),
        new("home.card.secondhand", "Ana sayfa", "İkinci El kartı", "Kartın üstünde görünür; boşsa kart yalnızca yazıyla görünür.", null),
        new("home.card.cafe", "Ana sayfa", "Vegan Food kartı", "Kartın üstünde görünür; boşsa kart yalnızca yazıyla görünür.", null),

        // ---- Sayfa başlıkları (renkli üst kısım; boşsa fil süslemesi)
        new(Hero("tamir"), "Sayfa başlıkları", "Tamir", HeroHint, null),
        new(Hero("atolyeler"), "Sayfa başlıkları", "Atölyeler", HeroHint, null),
        new(Hero("kurslar"), "Sayfa başlıkları", "Kurslar", HeroHint, null),
        new(Hero("etkinlikler"), "Sayfa başlıkları", "Etkinlikler", HeroHint, null),
        new(Hero("takvim"), "Sayfa başlıkları", "Takvim", HeroHint, null),
        new(Hero("ikinci-el"), "Sayfa başlıkları", "İkinci El", HeroHint, null),
        new(Hero("blog"), "Sayfa başlıkları", "Blog", HeroHint, null),
        new(Hero("topluluk"), "Sayfa başlıkları", "Topluluk", HeroHint, null),
        new(Hero("oneriler"), "Sayfa başlıkları", "Dilek ve öneriler", HeroHint, null),
        new(Hero("kayitlarim"), "Sayfa başlıkları", "Kayıtlarım", HeroHint, null),
    };

    private const string HeroHint = "Sayfanın renkli üst kısmında, sağda görünür; boşsa fil süslemesi kalır. Kare ya da dikey görsel önerilir.";

    public static SiteImageDefinition? Find(string key) => All.FirstOrDefault(d => d.Key == key);
}
