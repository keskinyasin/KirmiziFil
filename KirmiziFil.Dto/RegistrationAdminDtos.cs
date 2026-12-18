using KirmiziFil.Entities;

namespace KirmiziFil.Dto;

public enum RegistrationTarget
{
    Workshop,
    Event
}

/// <summary>Bir atölye/etkinliğin kayıt listesi ekranı.</summary>
public class RegistrationListDto
{
    public RegistrationTarget Target { get; set; }
    public int TargetId { get; set; }
    public string Title { get; set; } = "";

    /// <summary>Atölye altyapısındaki bir kurs mu?</summary>
    public bool IsCourse { get; set; }

    /// <summary>Sitedeki sayfası, örn. "/atolyeler/linol-baski".</summary>
    public string PublicPath { get; set; } = "";

    public DateTime? StartsAt { get; set; }
    public int SessionCount { get; set; }
    public string? Location { get; set; }

    /// <summary>null = sınırsız</summary>
    public int? Capacity { get; set; }

    /// <summary>Rezervasyon ücreti (yoksa boş).</summary>
    public decimal? DepositAmount { get; set; }

    /// <summary>Etkinlikte "Kayıt gerekmez" seçiliyse false.</summary>
    public bool AcceptsRegistrations { get; set; } = true;

    public bool IsPublished { get; set; }

    // ---- Asgari katılımcı ve iptal

    public int? MinParticipants { get; set; }
    public DateTime? DecisionAt { get; set; }

    /// <summary>Karar zamanı geldi ve onaylı kayıt asgari sayının altında.</summary>
    public bool NeedsDecision { get; set; }

    public DateTime? GoAheadAt { get; set; }
    public DateTime? CancelledAt { get; set; }
    public string? CancellationMessage { get; set; }
    public bool IsCancelled => CancelledAt is not null;

    public List<RegistrationItemDto> Items { get; set; } = new();

    public int ConfirmedCount => Items.Count(i => i.Status == RegistrationStatus.Confirmed);
    public int WaitlistedCount => Items.Count(i => i.Status == RegistrationStatus.Waitlisted);
    public int CancelledCount => Items.Count(i => i.Status == RegistrationStatus.Cancelled);
    public int AttendedCount => Items.Count(i => i.Status == RegistrationStatus.Confirmed && i.Attended == true);

    public bool HasFreeSpot => Capacity is null || ConfirmedCount < Capacity;
    public bool IsPast => StartsAt is not null && StartsAt < DateTime.Now;
}

public class RegistrationItemDto
{
    public int Id { get; set; }
    public string FullName { get; set; } = "";
    public string? Email { get; set; }
    public string? Phone { get; set; }
    public string? Note { get; set; }
    public RegistrationStatus Status { get; set; }
    public DateTime CreatedAt { get; set; }
    public string Source { get; set; } = "";
    public bool? Attended { get; set; }
    public DateTime? StatusChangedAt { get; set; }

    /// <summary>"en" ya da boş (Türkçe): e-postaların dili.</summary>
    public string? Language { get; set; }

    /// <summary>İptal edildiyse kim: "Visitor", "Panel", "Payment" (ödeme gelmedi).</summary>
    public string? CancelledBy { get; set; }

    // ---- Rezervasyon ücreti
    public decimal? DepositAmount { get; set; }
    public DateTime? PaymentDueAt { get; set; }
    public DateTime? PaidAt { get; set; }

    /// <summary>Havale açıklaması, örn. "KF-A1003-45".</summary>
    public string? PaymentReference { get; set; }

    public bool AwaitingPayment => Status == RegistrationStatus.Confirmed && DepositAmount > 0 && PaidAt is null;

    /// <summary>Bekleme listesindeki sırası (1'den başlar).</summary>
    public int? QueuePosition { get; set; }
}

/// <summary>Panelden elle eklenen kayıt (telefonla, mesajla ya da yüz yüze gelenler).</summary>
public class ManualRegistrationDto
{
    public string FullName { get; set; } = "";
    public string? Email { get; set; }
    public string? Phone { get; set; }
    public string? Note { get; set; }

    /// <summary>Kontenjan doluysa bekleme listesi yerine yine de onayla.</summary>
    public bool OverCapacity { get; set; }
}
