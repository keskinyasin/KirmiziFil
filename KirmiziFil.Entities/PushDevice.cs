namespace KirmiziFil.Entities;

/// <summary>
/// Bildirim almak için kaydolmuş bir tarayıcı/cihaz (telefon, bilgisayar).
/// Tarayıcının verdiği abonelik bilgileri; bir kullanıcının birden çok cihazı olabilir.
/// </summary>
public class PushDevice : BaseEntity
{
    public int UserId { get; set; }

    /// <summary>Tarayıcının bildirim servisindeki adresi (benzersiz).</summary>
    public string Endpoint { get; set; } = "";

    /// <summary>Şifreleme anahtarı (tarayıcıdan, base64url).</summary>
    public string P256dh { get; set; } = "";

    /// <summary>Kimlik doğrulama sırrı (tarayıcıdan, base64url).</summary>
    public string Auth { get; set; } = "";

    /// <summary>Listede gösterilecek ad, örn. "Android · Chrome".</summary>
    public string DeviceName { get; set; } = "";

    public DateTime? LastSentAt { get; set; }
}
