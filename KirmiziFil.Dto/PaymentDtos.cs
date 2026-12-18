namespace KirmiziFil.Dto;

/// <summary>Rezervasyon ücreti ayarları (panel → Sayfa Metinleri → Ödeme).</summary>
public sealed record PaymentSettingsDto(string Iban, string Recipient, int Hours);

/// <summary>Bir kaydın rezervasyon ücreti bilgisi (site, e-posta, Kayıtlarım).</summary>
public class PaymentInfoDto
{
    public decimal Amount { get; set; }
    public DateTime? DueAt { get; set; }
    public DateTime? PaidAt { get; set; }

    /// <summary>Havale açıklaması, örn. "KF-A1003-45".</summary>
    public string Reference { get; set; } = "";

    public string Iban { get; set; } = "";
    public string Recipient { get; set; } = "";

    public bool IsPaid => PaidAt is not null;
}
