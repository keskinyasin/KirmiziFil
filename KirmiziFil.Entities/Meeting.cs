namespace KirmiziFil.Entities;

/// <summary>Toplantı türü: ekip/gönüllü toplantısı, etkinlik sonrası rapor ya da dışarıyla görüşme.</summary>
public enum MeetingKind
{
    Team = 0,
    ActivityReport = 1,
    External = 2
}

/// <summary>Toplantıda alınan kararın durumu.</summary>
public enum DecisionStatus
{
    /// <summary>Henüz bilgi yok.</summary>
    Pending = 0,

    /// <summary>Üzerinde çalışılıyor.</summary>
    InProgress = 1,

    Done = 2,

    /// <summary>Yapılmadı ya da vazgeçildi.</summary>
    NotDone = 3
}

/// <summary>Toplantı notu (tutanak): kim katıldı, neler konuşuldu, ne karar verildi ve kararlar yapıldı mı.</summary>
public class Meeting : BaseEntity
{
    public MeetingKind Kind { get; set; }

    public string Title { get; set; } = "";

    public DateTime StartsAt { get; set; }

    public DateTime? EndsAt { get; set; }

    public string? Location { get; set; }

    /// <summary>Dış toplantıda görüşülen kurum/kişi.</summary>
    public string? Organization { get; set; }

    // ---- Etkinlik sonrası rapor: hangi atölye/kurs ya da etkinlik

    public int? WorkshopId { get; set; }

    public Workshop? Workshop { get; set; }

    public int? EventId { get; set; }

    public Event? Event { get; set; }

    /// <summary>Kaydederken alınan sayı: onaylı kayıt.</summary>
    public int? RegisteredCount { get; set; }

    /// <summary>Kaydederken alınan sayı: yoklamada gelen (yoklama alınmadıysa boş).</summary>
    public int? AttendedCount { get; set; }

    // ---- İçerik

    /// <summary>Gündem maddeleri (her satır bir madde).</summary>
    public string? Agenda { get; set; }

    public string? Notes { get; set; }

    public List<MeetingParticipant> Participants { get; set; } = new();

    public List<MeetingDecision> Decisions { get; set; } = new();

    public int? CreatedByUserId { get; set; }

    public DateTime UpdatedAt { get; set; }

    /// <summary>Katılımcılara en son e-postayla gönderildiği zaman.</summary>
    public DateTime? EmailedAt { get; set; }
}

public class MeetingParticipant
{
    public int Id { get; set; }

    public int MeetingId { get; set; }

    public string Name { get; set; } = "";

    public string? Email { get; set; }

    /// <summary>Görevi ya da kurumu, örn. "Gönüllü", "Belediye kültür md.".</summary>
    public string? Role { get; set; }

    /// <summary>Panel kullanıcısıysa (e-postada "Panelde aç" bağlantısı gider).</summary>
    public int? UserId { get; set; }

    /// <summary>false: davetliydi ama katılamadı.</summary>
    public bool IsPresent { get; set; } = true;

    public int SortOrder { get; set; }
}

/// <summary>Toplantıda alınan karar: kim yapacak, ne zamana kadar, yapıldı mı.</summary>
public class MeetingDecision
{
    public int Id { get; set; }

    public int MeetingId { get; set; }

    public Meeting? Meeting { get; set; }

    public string Text { get; set; } = "";

    /// <summary>Sorumlu (serbest metin).</summary>
    public string? Owner { get; set; }

    /// <summary>Sorumlu bir panel kullanıcısıysa (hatırlatma ona da gider).</summary>
    public int? OwnerUserId { get; set; }

    public DateTime? DueDate { get; set; }

    public DecisionStatus Status { get; set; } = DecisionStatus.Pending;

    /// <summary>Durumla ilgili kısa not, örn. "Bütçe çıkmadı, Mart'a kaldı".</summary>
    public string? StatusNote { get; set; }

    public DateTime? StatusChangedAt { get; set; }

    public int? StatusChangedByUserId { get; set; }

    /// <summary>"Durumu belli değil" hatırlatmasının en son gönderildiği zaman.</summary>
    public DateTime? LastReminderAt { get; set; }

    public int SortOrder { get; set; }
}

/// <summary>Toplantı şablonu: aynı düzende not tutmak için hazır başlık, gündem, not iskeleti ve katılımcılar.</summary>
public class MeetingTemplate
{
    public int Id { get; set; }

    public string Name { get; set; } = "";

    public MeetingKind Kind { get; set; }

    public string? Title { get; set; }

    public string? Location { get; set; }

    public string? Agenda { get; set; }

    /// <summary>Notlar alanına gelecek iskelet (alt başlıklar).</summary>
    public string? NotesOutline { get; set; }

    /// <summary>Hazır katılımcılar (JSON).</summary>
    public string? ParticipantsJson { get; set; }

    public int SortOrder { get; set; }

    public DateTime CreatedAt { get; set; }
}
