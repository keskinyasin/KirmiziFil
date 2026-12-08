namespace KirmiziFil.Business.Notifications;

/// <summary>
/// Telefon/bilgisayar bildirimleri (Web Push) ayarları: appsettings "Push" bölümü.
/// Anahtarlar boşsa ilk çalıştırmada üretilir ve KeyFile'a (App_Data, Git'e girmez) yazılır.
/// Yayında anahtarları ortam değişkenleriyle vermek de mümkün: Push__PublicKey, Push__PrivateKey.
/// </summary>
public class PushOptions
{
    /// <summary>Bildirim servislerinin size ulaşabileceği adres, örn. "mailto:bilgi@kirmizifil.com".</summary>
    public string Subject { get; set; } = "mailto:bilgi@kirmizifil.com";

    public string? PublicKey { get; set; }

    public string? PrivateKey { get; set; }

    /// <summary>Üretilen anahtarların saklandığı dosya (Program.cs'te App_Data/push-keys.json).</summary>
    public string? KeyFile { get; set; }
}
