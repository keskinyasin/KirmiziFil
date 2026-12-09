using KirmiziFil.Entities;

namespace KirmiziFil.Dto;

/// <summary>Bu dönemin sayısı ve bir önceki eşit uzunluktaki dönemin sayısı.</summary>
public record MetricDto(int Value, int Previous)
{
    /// <summary>Önceki döneme göre değişim yüzdesi; önceki dönem 0 ise boş.</summary>
    public int? Change => Previous == 0 ? null : (int)Math.Round((Value - Previous) * 100.0 / Previous);
}

public record PercentMetricDto(int? Value, int? Previous)
{
    /// <summary>Yüzde puanı farkı.</summary>
    public int? Change => Value is int v && Previous is int p ? v - p : null;
}

public class MonthlyRegistrationsDto
{
    public DateTime Month { get; set; }
    public int Workshop { get; set; }
    public int Course { get; set; }
    public int Event { get; set; }
    public int Total => Workshop + Course + Event;
}

public class TopActivityDto
{
    public CalendarKind Kind { get; set; }
    public int Id { get; set; }
    public string Title { get; set; } = "";
    public DateTime Start { get; set; }
    public int Confirmed { get; set; }
    public int Waitlisted { get; set; }
    public int? Capacity { get; set; }

    public string AdminSlug => Kind switch
    {
        CalendarKind.Course => "kurslar",
        CalendarKind.Workshop => "atolyeler",
        _ => "etkinlikler"
    };
}

public class KindCountDto
{
    public CalendarKind Kind { get; set; }
    public int Held { get; set; }
    public int Upcoming { get; set; }
    public int Cancelled { get; set; }
}

/// <summary>İstatistik sayfasının "Etkinlikler ve kayıtlar" ve "Topluluk" bölümleri.</summary>
public class ActivityStatsDto
{
    public int Days { get; set; }
    public DateTime From { get; set; }

    // ---- Kartlar (önceki döneme göre) ----

    public MetricDto Registrations { get; set; } = new(0, 0);
    public PercentMetricDto AttendanceRate { get; set; } = new(null, null);
    public MetricDto Cancellations { get; set; } = new(0, 0);
    public MetricDto Suggestions { get; set; } = new(0, 0);

    public int CancelledByVisitor { get; set; }
    public int CancelledByPanel { get; set; }

    /// <summary>Kimin iptal ettiği kaydedilmeden önceki iptaller.</summary>
    public int CancelledUnknown { get; set; }

    public int Waitlisted { get; set; }

    // ---- Kayıtlar ----

    /// <summary>Son 12 ay, türe göre.</summary>
    public List<MonthlyRegistrationsDto> Monthly { get; set; } = new();

    /// <summary>Bu dönemde yapılmış atölye/etkinliklerin kayıt sonuçları (kurslar hariç).</summary>
    public int OutcomeAttended { get; set; }
    public int OutcomeAbsent { get; set; }
    public int OutcomeUnmarked { get; set; }
    public int OutcomeCancelled { get; set; }
    public int OutcomeTotal => OutcomeAttended + OutcomeAbsent + OutcomeUnmarked + OutcomeCancelled;

    // ---- Buluşmalar ----

    public List<KindCountDto> Kinds { get; set; } = new();
    public int Held => Kinds.Sum(k => k.Held);
    public int Upcoming => Kinds.Sum(k => k.Upcoming);
    public int CancelledActivities => Kinds.Sum(k => k.Cancelled);

    /// <summary>İptal edilenlerden asgari katılımcıya ulaşamayanlar.</summary>
    public int CancelledForMinimum { get; set; }

    /// <summary>Kontenjanlı ve yapılmış buluşmalarda ortalama doluluk (%).</summary>
    public int? AverageFill { get; set; }

    public List<TopActivityDto> Top { get; set; } = new();

    // ---- Kurslar ----

    public int? CourseAttendanceRate { get; set; }
    public int Certificates { get; set; }
    public int CoursesFinished { get; set; }

    // ---- Topluluk ----

    public List<(SuggestionTopic Topic, int Count)> SuggestionTopics { get; set; } = new();
    public List<(SuggestionStatus Status, int Count)> SuggestionStatuses { get; set; } = new();
    public int SuggestionsUnread { get; set; }

    public int RepairRequests { get; set; }
    public List<(string Category, int Count)> RepairCategories { get; set; } = new();
    public List<(RepairRequestStatus Status, int Count)> RepairStatuses { get; set; } = new();

    public int NewsletterTotal { get; set; }
    public MetricDto NewsletterNew { get; set; } = new(0, 0);

    public int RemindersPush { get; set; }
    public int RemindersEmail { get; set; }
    public int RemindersNone { get; set; }
}
