namespace KirmiziFil.Dto;

/// <summary>Kursun ders ders yoklama ekranı.</summary>
public class CourseAttendanceDto
{
    public int CourseId { get; set; }
    public string Title { get; set; } = "";
    public string? Instructor { get; set; }
    public bool CertificateEnabled { get; set; }
    public int CertificateMinAttendance { get; set; }

    /// <summary>Son ders bitti mi?</summary>
    public bool IsFinished { get; set; }

    public List<AttendanceLessonDto> Lessons { get; set; } = new();
    public List<ParticipantAttendanceDto> Participants { get; set; } = new();

    /// <summary>Sayfa açılınca seçili gelecek ders: bugünkü, yoksa en son başlamış, yoksa ilki.</summary>
    public int? DefaultLessonId { get; set; }

    public int EligibleCount => Participants.Count(p => p.Eligible);
}

public class AttendanceLessonDto
{
    public int Id { get; set; }
    public int Number { get; set; }
    public DateTime StartDate { get; set; }
    public DateTime EndDate { get; set; }
    public string? Topic { get; set; }
    public bool HasStarted => StartDate <= DateTime.Now;
}

public class ParticipantAttendanceDto
{
    public int RegistrationId { get; set; }
    public string FullName { get; set; } = "";
    public string? Email { get; set; }
    public string? Phone { get; set; }

    /// <summary>Ders Id → geldi mi (işaretlenmemiş dersler yok).</summary>
    public Dictionary<int, bool> Marks { get; set; } = new();

    public int AttendedCount { get; set; }

    /// <summary>Tüm derslere göre devam oranı (yüzde).</summary>
    public int Percent { get; set; }

    /// <summary>Kurs bitti, sertifika açık ve devam oranı yeterli.</summary>
    public bool Eligible { get; set; }
}

/// <summary>Yazdırılacak katılım sertifikası.</summary>
public class CertificateDto
{
    public int RegistrationId { get; set; }
    public string FullName { get; set; } = "";
    public string CourseTitle { get; set; } = "";
    public string DateRange { get; set; } = "";
    public double Hours { get; set; }
    public int LessonCount { get; set; }
    public int AttendedCount { get; set; }
    public string? Instructor { get; set; }

    /// <summary>Sertifika numarası, örn. "KF-012-0045-3F9A".</summary>
    public string Code { get; set; } = "";

    public DateTime IssuedAt { get; set; }
}
