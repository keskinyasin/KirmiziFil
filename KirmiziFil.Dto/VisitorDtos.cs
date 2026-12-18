using KirmiziFil.Entities;

namespace KirmiziFil.Dto;

/// <summary>"Kayıtlarım" sayfasındaki bir kayıt.</summary>
public class VisitorRegistrationDto
{
    public RegistrationTarget Target { get; set; }
    public int RegistrationId { get; set; }
    public int ActivityId { get; set; }
    public bool IsCourse { get; set; }
    public string Title { get; set; } = "";
    public string PublicPath { get; set; } = "";
    public string? Location { get; set; }

    public string Noun => ActivityKinds.Noun(Target, IsCourse);

    /// <summary>İlk buluşma / dersin başlangıcı.</summary>
    public DateTime? StartsAt { get; set; }

    /// <summary>Son buluşmanın bitişi (geçmiş mi diye).</summary>
    public DateTime? EndsAt { get; set; }

    /// <summary>Kurslarda ve çok buluşmalı atölyelerde sıradaki buluşma.</summary>
    public DateTime? NextSessionAt { get; set; }

    public int SessionCount { get; set; }

    public RegistrationStatus Status { get; set; }

    /// <summary>Atölye/etkinlik iptal edildi mi?</summary>
    public bool ActivityCancelled { get; set; }

    public DateTime RegisteredAt { get; set; }

    /// <summary>Rezervasyon ücreti bilgisi (yoksa boş). Ödeme bekleniyorsa IBAN, kod ve son zaman.</summary>
    public PaymentInfoDto? Payment { get; set; }

    public bool IsPast => (EndsAt ?? StartsAt) is DateTime end && end < DateTime.Now;

    /// <summary>Ziyaretçi kendisi iptal edebilir: başlamadan önce ve aktif kayıtsa.</summary>
    public bool CanCancel => Status != RegistrationStatus.Cancelled && !ActivityCancelled && StartsAt > DateTime.Now;
}

public class VisitorRegistrationsDto
{
    public string Email { get; set; } = "";
    public List<VisitorRegistrationDto> Upcoming { get; set; } = new();
    public List<VisitorRegistrationDto> Past { get; set; } = new();
}
