namespace KirmiziFil.Dto;

/// <summary>Panelde bir atölye/kurs/etkinliğin düzenleyen erişimleri listesi.</summary>
public class OrganizerAccessDto
{
    public int Id { get; set; }
    public string FullName { get; set; } = "";
    public string Email { get; set; } = "";
    public string? Phone { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime LinkCreatedAt { get; set; }
    public DateTime ExpiresAt { get; set; }
    public DateTime? RevokedAt { get; set; }
    public DateTime? CommitmentAcceptedAt { get; set; }
    public DateTime? LastUsedAt { get; set; }
    public int MessageCount { get; set; }

    public bool IsRevoked => RevokedAt is not null;
    public bool IsExpired => !IsRevoked && ExpiresAt < DateTime.Now;
    public bool IsActive => !IsRevoked && !IsExpired;
}

public class OrganizerAccessCreateDto
{
    public string FullName { get; set; } = "";
    public string Email { get; set; } = "";
    public string? Phone { get; set; }

    /// <summary>Boşsa: son buluşmadan 7 gün sonrası.</summary>
    public DateTime? ExpiresAt { get; set; }
}

/// <summary>Yeni ya da yenilenen bağlantı. Url yalnızca bu an gösterilir; sonra bir daha görülemez.</summary>
public class OrganizerLinkResultDto
{
    public bool Succeeded { get; init; }
    public string? Error { get; init; }
    public string Url { get; init; } = "";
    public string FullName { get; init; } = "";
    public string? Phone { get; init; }
    public string Email { get; init; } = "";
    public bool Emailed { get; init; }
    public DateTime ExpiresAt { get; init; }

    public static OrganizerLinkResultDto Fail(string error) => new() { Error = error };
}

/// <summary>Düzenleyen sayfası: kim, hangi buluşma ve (taahhüt kabul edildiyse) katılımcılar.</summary>
public class OrganizerSessionDto
{
    public int AccessId { get; set; }
    public string OrganizerName { get; set; } = "";
    public string OrganizerEmail { get; set; } = "";
    public DateTime ExpiresAt { get; set; }
    public DateTime? CommitmentAcceptedAt { get; set; }
    public bool CanSeeParticipants => CommitmentAcceptedAt is not null;

    /// <summary>Taahhüt kabul edilmediyse yalnızca başlık, tarih ve yer dolu; kişi listesi boş.</summary>
    public RegistrationListDto List { get; set; } = new();

    /// <summary>Kurslarda ders ders yoklama.</summary>
    public CourseAttendanceDto? Course { get; set; }

    /// <summary>Son 24 saatte daha kaç e-posta gönderebilir.</summary>
    public int MessagesLeft { get; set; }
}

/// <summary>Kimlere gönderilecek: "onayli", "hepsi", "bekleme" ya da tek bir kayıt numarası.</summary>
public class OrganizerMessageDto
{
    public string Recipients { get; set; } = "onayli";
    public string Subject { get; set; } = "";
    public string Message { get; set; } = "";
}

public enum OrganizerOpenStatus
{
    Ok,
    NotFound,
    Expired,
    Revoked
}
