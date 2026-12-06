namespace KirmiziFil.Entities;

/// <summary>
/// Kayıt alınan buluşma (atölye, etkinlik): asgari katılımcı kuralı ve iptal bilgisi.
/// Karar zamanı geldiğinde onaylı kayıt sayısı asgari sayının altındaysa yönetici
/// "İptal et ve bildir" ya da "Yine de yap" der.
/// </summary>
public interface IActivity
{
    /// <summary>En az katılımcı; boşsa kural yok.</summary>
    int? MinParticipants { get; set; }

    /// <summary>Başlangıçtan kaç saat önce karar verilecek (örn. 24).</summary>
    int? DecisionHoursBefore { get; set; }

    /// <summary>Yönetici sayı tutmasa da "Yine de yap" dediyse.</summary>
    DateTime? GoAheadAt { get; set; }

    /// <summary>Yöneticiye karar hatırlatması gönderildiyse.</summary>
    DateTime? DecisionNotifiedAt { get; set; }

    /// <summary>İptal edildiyse zamanı; sitede "İptal edildi" görünür, kayıt kapanır.</summary>
    DateTime? CancelledAt { get; set; }

    /// <summary>Katılımcılara gönderilen iptal mesajı.</summary>
    string? CancellationMessage { get; set; }
}
