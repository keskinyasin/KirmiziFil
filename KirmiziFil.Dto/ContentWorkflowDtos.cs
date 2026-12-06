namespace KirmiziFil.Dto;

/// <summary>Bir içeriğin (blog, atölye, etkinlik) paneldeki durumu. Zamanlandı yalnızca blog içindir.</summary>
public enum ContentState
{
    Draft,
    PendingReview,
    ChangesRequested,
    Scheduled,
    Published
}

/// <summary>Formdaki hangi düğmeye basıldığı.</summary>
public enum ContentSaveAction
{
    /// <summary>Taslak olarak kaydet (yayındaysa yayından kaldırır).</summary>
    SaveDraft,

    /// <summary>Editör: onaya gönder.</summary>
    SubmitForReview,

    /// <summary>Yönetici: yayınla / yayındaysa güncelle.</summary>
    Publish,

    /// <summary>Yönetici: notla birlikte editöre geri gönder.</summary>
    RequestChanges
}

/// <summary>İşlemi yapan panel kullanıcısı.</summary>
public class ContentActorDto
{
    public int UserId { get; set; }
    public bool IsAdmin { get; set; }
}
