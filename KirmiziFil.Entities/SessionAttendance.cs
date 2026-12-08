namespace KirmiziFil.Entities;

/// <summary>Kurslarda ders ders yoklama: bir katılımcının bir derse gelip gelmediği.</summary>
public class SessionAttendance
{
    public int Id { get; set; }

    public int SessionId { get; set; }

    public int RegistrationId { get; set; }

    /// <summary>true geldi, false gelmedi (işaretlenmemişse kayıt yoktur).</summary>
    public bool Attended { get; set; }

    public DateTime MarkedAt { get; set; }
}
