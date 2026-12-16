namespace KirmiziFil.Entities;

/// <summary>Düzenleyen erişiminin bağlı olduğu tür (RegistrationTarget ile aynı sırada).</summary>
public enum OrganizerTarget
{
    Workshop = 0,
    Event = 1
}

/// <summary>
/// Editör ya da yönetici olmayan atölye/kurs/etkinlik düzenleyenine verilen kişiye özel gizli bağlantı.
/// Bağlantının kendisi saklanmaz; yalnızca SHA-256 özeti tutulur. Süresi dolan ya da kapatılan bağlantı çalışmaz.
/// Düzenleyen ilk girişte gizlilik taahhüdünü kabul eder; kabul tarihi kaydedilir.
/// </summary>
public class OrganizerAccess : BaseEntity
{
    public OrganizerTarget Target { get; set; }
    public int TargetId { get; set; }

    public string FullName { get; set; } = "";
    public string Email { get; set; } = "";
    public string? Phone { get; set; }

    /// <summary>Bağlantıdaki gizli anahtarın SHA-256 özeti (hex).</summary>
    public string TokenHash { get; set; } = "";

    /// <summary>Geçerli bağlantının oluşturulduğu an (yenilenince değişir, eski bağlantı çalışmaz).</summary>
    public DateTime LinkCreatedAt { get; set; }

    public DateTime ExpiresAt { get; set; }

    /// <summary>Yönetici erişimi kapattıysa.</summary>
    public DateTime? RevokedAt { get; set; }

    /// <summary>Gizlilik taahhüdünü kabul ettiği an; kabul etmeden katılımcı bilgilerini göremez.</summary>
    public DateTime? CommitmentAcceptedAt { get; set; }

    public DateTime? LastUsedAt { get; set; }

    public int? CreatedByUserId { get; set; }
}

/// <summary>Düzenleyenin katılımcılara gönderdiği e-postaların kaydı (içerik saklanmaz).</summary>
public class OrganizerMessage : BaseEntity
{
    public int OrganizerAccessId { get; set; }
    public string Subject { get; set; } = "";
    public int RecipientCount { get; set; }
}
