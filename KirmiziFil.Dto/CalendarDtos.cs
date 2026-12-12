namespace KirmiziFil.Dto;

/// <summary>Takvimdeki renk ve filtre türü.</summary>
public enum CalendarKind
{
    Workshop,
    Course,
    Event,

    /// <summary>Kategorisi Repair olan etkinlik.</summary>
    Repair,

    /// <summary>Toplantı notu (yalnızca panel takviminde).</summary>
    Meeting
}

/// <summary>Takvimdeki tek bir buluşma: atölye/kurs oturumu ya da etkinlik.</summary>
public class CalendarEntryDto
{
    public CalendarKind Kind { get; set; }
    public RegistrationTarget Target { get; set; }
    public int ActivityId { get; set; }

    /// <summary>Atölye/kurs oturumu; etkinlikte 0.</summary>
    public int SessionId { get; set; }

    public string Title { get; set; } = "";
    public string Slug { get; set; } = "";
    public DateTime Start { get; set; }
    public DateTime? End { get; set; }
    public string? Location { get; set; }

    /// <summary>Sitedeki sayfa, örn. "/kurslar/seramik-101".</summary>
    public string PublicPath { get; set; } = "";

    /// <summary>Paneldeki tür: "atolyeler", "kurslar", "etkinlikler".</summary>
    public string AdminSlug { get; set; } = "";

    /// <summary>Toplantılarda paneldeki sayfa, örn. "/admin/toplantilar/12".</summary>
    public string? AdminPath { get; set; }

    public bool IsMeeting => Kind == CalendarKind.Meeting;

    /// <summary>Çok oturumluysa kaçıncı buluşma/ders.</summary>
    public int? Lesson { get; set; }

    public int LessonCount { get; set; } = 1;
    public string? Topic { get; set; }

    public bool IsCancelled { get; set; }
    public ContentState State { get; set; }

    /// <summary>Kayıt alınıyor mu (etkinliklerde katılım türüne göre)?</summary>
    public bool HasRegistration { get; set; }

    public int? Capacity { get; set; }
    public int Confirmed { get; set; }
    public int Waitlisted { get; set; }
    public bool IsFree { get; set; }

    /// <summary>Asgari katılımcıya ulaşılmadı, karar zamanı geldi (yalnızca panel).</summary>
    public bool NeedsDecision { get; set; }

    public bool IsPublished => State == ContentState.Published;
    public bool IsPast => (End ?? Start) < DateTime.Now;

    /// <summary>Filtre ve renk için: "atolye", "kurs", "etkinlik", "repair".</summary>
    public string KindSlug => CalendarKinds.Slug(Kind);

    public string KindName => CalendarKinds.Name(Kind);

    /// <summary>Başlık + ders bilgisi, örn. "Seramik 101 · 3. ders".</summary>
    public string DisplayTitle => Lesson is int n
        ? $"{Title} · {n}. {(Kind == CalendarKind.Course ? "ders" : "buluşma")}"
        : Title;

    /// <summary>Sitede gösterilecek kontenjan durumu (yer çoksa boş).</summary>
    public string? SpotsText
    {
        get
        {
            if (!HasRegistration || IsCancelled || IsPast || Capacity is not int capacity)
            {
                return null;
            }

            var left = capacity - Confirmed;

            return left switch
            {
                <= 0 => "Dolu · bekleme listesi",
                <= 3 => $"Son {left} yer",
                _ => null
            };
        }
    }
}

/// <summary>Kaydedilmek üzere olan buluşmayla aynı saatteki başka bir buluşma.</summary>
public class CalendarConflictDto
{
    public CalendarKind Kind { get; set; }
    public string Title { get; set; } = "";
    public DateTime Start { get; set; }
    public DateTime End { get; set; }
    public string? Location { get; set; }

    /// <summary>Panelde düzenleme sayfası.</summary>
    public string AdminPath { get; set; } = "";

    public bool IsPublished { get; set; }

    /// <summary>Kaydedilen buluşmanın hangi oturumu/dersiyle çakışıyor (birden çok oturumda).</summary>
    public int? OwnLesson { get; set; }
}

public static class CalendarKinds
{
    /// <summary>Sitedeki türler.</summary>
    public static readonly CalendarKind[] All = [CalendarKind.Workshop, CalendarKind.Course, CalendarKind.Event, CalendarKind.Repair];

    /// <summary>Panel takvimindeki türler (toplantılar dahil).</summary>
    public static readonly CalendarKind[] Panel = [.. All, CalendarKind.Meeting];

    public static string Slug(CalendarKind kind) => kind switch
    {
        CalendarKind.Workshop => "atolye",
        CalendarKind.Course => "kurs",
        CalendarKind.Repair => "repair",
        CalendarKind.Meeting => "toplanti",
        _ => "etkinlik"
    };

    public static string Name(CalendarKind kind) => kind switch
    {
        CalendarKind.Workshop => "Atölye",
        CalendarKind.Course => "Kurs",
        CalendarKind.Repair => "Repair",
        CalendarKind.Meeting => "Toplantı",
        _ => "Etkinlik"
    };

    public static CalendarKind? FromSlug(string? slug) => All.Cast<CalendarKind?>().FirstOrDefault(k => Slug(k!.Value) == slug);

    public static CalendarKind? FromPanelSlug(string? slug) => Panel.Cast<CalendarKind?>().FirstOrDefault(k => Slug(k!.Value) == slug);
}
