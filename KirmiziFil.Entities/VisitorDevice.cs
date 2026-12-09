namespace KirmiziFil.Entities;

/// <summary>
/// Hatırlatma bildirimi almak isteyen ziyaretçinin tarayıcısı/telefonu (Web Push aboneliği).
/// Ziyaretçinin hesabı yoktur: cihaz ya kayıt sonrası belirli bir etkinliğe bağlanır (Links)
/// ya da "Kayıtlarım"da e-posta doğrulanınca o adresin bütün kayıtlarına (Email).
/// </summary>
public class VisitorDevice : BaseEntity
{
    /// <summary>Tarayıcının bildirim servisindeki adresi (benzersiz).</summary>
    public string Endpoint { get; set; } = "";

    public string P256dh { get; set; } = "";

    public string Auth { get; set; } = "";

    /// <summary>Örn. "Android · Chrome".</summary>
    public string DeviceName { get; set; } = "";

    /// <summary>Doğrulanmış e-posta (küçük harf). Bu adresle yapılan tüm kayıtların hatırlatmaları gelir.</summary>
    public string? Email { get; set; }

    public DateTime? LastSentAt { get; set; }

    public List<VisitorDeviceLink> Links { get; set; } = new();
}

/// <summary>Kayıt olduktan hemen sonra "hatırlatma al" denince cihaz o kayda bağlanır.</summary>
public class VisitorDeviceLink
{
    public int Id { get; set; }

    public int VisitorDeviceId { get; set; }

    public VisitorDevice? Device { get; set; }

    /// <summary>true: etkinlik, false: atölye/kurs.</summary>
    public bool IsEvent { get; set; }

    public int ActivityId { get; set; }

    /// <summary>Kayıttaki e-posta (küçük harf).</summary>
    public string Email { get; set; } = "";

    public DateTime CreatedAt { get; set; }
}
