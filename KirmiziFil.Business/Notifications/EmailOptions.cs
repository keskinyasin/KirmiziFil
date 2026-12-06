namespace KirmiziFil.Business.Notifications;

/// <summary>
/// appsettings.json → "Email". Geliştirmede Mode = "Pickup": e-postalar gönderilmez,
/// PickupDirectory klasörüne .eml dosyası olarak yazılır (çift tıklayınca açılır).
/// Yayında Mode = "Smtp" ve bir gönderim servisinin (Brevo, Mailgun…) SMTP bilgileri girilir;
/// şifre User Secrets ya da sunucu ortam değişkeninde tutulur, depoya yazılmaz.
/// </summary>
public class EmailOptions
{
    public string Mode { get; set; } = "Pickup";

    public string FromAddress { get; set; } = "bilgi@kirmizifil.com";

    public string FromName { get; set; } = "Kırmızı Fil";

    /// <summary>Pickup modunda .eml dosyalarının yazılacağı klasör (tam yol).</summary>
    public string PickupDirectory { get; set; } = "";

    /// <summary>E-postalardaki bağlantılar için sitenin adresi, örn. https://kirmizifil.com</summary>
    public string SiteUrl { get; set; } = "https://localhost:7285";

    public SmtpOptions Smtp { get; set; } = new();
}

public class SmtpOptions
{
    public string Host { get; set; } = "";
    public int Port { get; set; } = 587;
    public string UserName { get; set; } = "";
    public string Password { get; set; } = "";
    public bool EnableSsl { get; set; } = true;
}
