namespace KirmiziFil.Business.Demo;

/// <summary>
/// Demo site ayarları ("Demo" bölümü; sunucuda ortam değişkeni Demo__Enabled=true …).
/// Açıkken: site örnek içerikle dolar, giriş sayfasında demo hesabı yazar, veriler her gece sıfırlanır,
/// e-posta gönderilmez (klasöre yazılır) ve Google tabloya bağlanılmaz. Gerçek sitede kapalıdır.
/// </summary>
public class DemoOptions
{
    public bool Enabled { get; set; }

    /// <summary>Herkese açık demo yönetici hesabı (giriş sayfasında yazar; gerçek şifre değildir).</summary>
    public string AdminEmail { get; set; } = "demo@kirmizifil.com";

    public string AdminPassword { get; set; } = "Demo2026!";

    /// <summary>Her gece bu saatte (sunucu saati) veriler sıfırlanır.</summary>
    public int ResetHour { get; set; } = 4;

    /// <summary>Demo'da DeepL çevirisi açık mı (kotayı korumak için varsayılan kapalı).</summary>
    public bool AllowTranslation { get; set; }
}
