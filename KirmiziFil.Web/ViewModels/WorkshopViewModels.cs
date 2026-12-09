using System.Globalization;
using KirmiziFil.Dto;

namespace KirmiziFil.Web.ViewModels;

public class WorkshopIndexViewModel
{
    private static readonly CultureInfo Turkish = new("tr-TR");

    /// <summary>Aynı görünüm kurslar sayfasında da kullanılır.</summary>
    public bool IsCourse { get; set; }

    public PageHeroViewModel Hero { get; set; } = new();
    public List<WorkshopInfo> Workshops { get; set; } = new();

    /// <summary>Atölyeler ilk oturumlarının ayına göre gruplanmış ("Aralık 2026"…).</summary>
    public List<WorkshopMonthGroup> Months => Workshops
        .GroupBy(w => w.FirstStart is DateTime d ? new DateTime(d.Year, d.Month, 1) : DateTime.MaxValue.Date)
        .OrderBy(g => g.Key)
        .Select(g => new WorkshopMonthGroup
        {
            Title = g.Key == DateTime.MaxValue.Date ? "Tarihi yakında" : g.Key.ToString("MMMM yyyy", Turkish),
            Workshops = g.ToList()
        })
        .ToList();
}

public class WorkshopMonthGroup
{
    public string Title { get; set; } = "";
    public List<WorkshopInfo> Workshops { get; set; } = new();
}

public class WorkshopDetailViewModel
{
    public bool IsCourse { get; set; }

    public WorkshopInfo Workshop { get; set; } = new();
    public RegistrationFormModel Form { get; set; } = new();
    public bool IsRegistrationOpen { get; set; }

    /// <summary>Son başarılı kaydın sonucu: "Confirmed" ya da "Waitlisted"</summary>
    public string? RegistrationResult { get; set; }

    /// <summary>Kayıt sonrası "hatırlatmayı telefona al" için imzalı belirteç.</summary>
    public string? ReminderToken { get; set; }
}

/// <summary>Kart ve detay sayfası için atölyenin biçimlendirilmiş hâli.</summary>
public class WorkshopInfo
{
    private static readonly CultureInfo Turkish = new("tr-TR");
    private static readonly string[] Colors = ["red", "green", "yellow", "blue"];

    public int Id { get; set; }
    public string Title { get; set; } = "";
    public string Slug { get; set; } = "";
    public string Url { get; set; } = "#";
    public string Color { get; set; } = "red";
    public string Summary { get; set; } = "";
    public string Description { get; set; } = "";
    public string? Instructor { get; set; }
    public string? Location { get; set; }
    public string PriceText { get; set; } = "";
    public bool IsFree { get; set; }
    public string DateText { get; set; } = "";

    /// <summary>İlk oturumun başlangıcı (ay gruplaması için).</summary>
    public DateTime? FirstStart { get; set; }
    public string? SessionCountText { get; set; }
    public List<string> Sessions { get; set; } = new();
    public CoverImageViewModel? Cover { get; set; }

    public bool IsCancelled { get; set; }

    // ---- Kurslarda

    public bool IsCourse { get; set; }
    public string? LevelText { get; set; }
    public string? AgeGroup { get; set; }
    public string? Prerequisites { get; set; }

    /// <summary>Örn. "3 taksit × ₺1.500".</summary>
    public string? InstallmentText { get; set; }

    public string? PricingNote { get; set; }

    /// <summary>Ders programı: tarih ve konu.</summary>
    public List<(string When, string? Topic)> Lessons { get; set; } = new();

    /// <summary>null = sınırsız</summary>
    public int? Capacity { get; set; }

    /// <summary>null = sınırsız</summary>
    public int? SpotsLeft { get; set; }

    public bool IsFull => SpotsLeft is <= 0;

    public string SpotsText => IsCancelled ? "İptal edildi" : SpotsLeft switch
    {
        null => "Kontenjan sınırsız",
        <= 0 => "Dolu · bekleme listesi açık",
        <= 3 => $"Son {SpotsLeft} yer",
        _ => $"{SpotsLeft} yer var"
    };

    public static WorkshopInfo FromDto(WorkshopDto entity)
    {
        var confirmedCount = entity.ConfirmedCount;
        var sessions = entity.Sessions.OrderBy(s => s.StartDate).ToList();
        var first = sessions.FirstOrDefault();
        var isCourse = entity.Kind == KirmiziFil.Entities.WorkshopKind.Course;

        return new WorkshopInfo
        {
            Id = entity.Id,
            Title = entity.Title,
            Slug = entity.Slug,
            Url = ActivityKinds.PublicPath(entity.Kind, entity.Slug),
            IsCourse = isCourse,
            LevelText = isCourse ? KirmiziFil.Entities.CourseLevels.Name(entity.Level ?? KirmiziFil.Entities.CourseLevel.AllLevels) : null,
            AgeGroup = entity.AgeGroup,
            Prerequisites = entity.Prerequisites,
            InstallmentText = isCourse ? ActivityKinds.InstallmentText(entity.Price, entity.InstallmentCount, Turkish) : null,
            PricingNote = entity.PricingNote,
            Lessons = sessions.Select(s => (FormatSession(s), string.IsNullOrWhiteSpace(s.Topic) ? null : s.Topic)).ToList(),
            Color = ColorFor(entity.Id),
            Summary = entity.Summary,
            Description = entity.Description,
            Instructor = entity.Instructor,
            Location = entity.Location,
            IsFree = entity.Price <= 0,
            PriceText = entity.Price <= 0 ? "Ücretsiz" : entity.Price.ToString("C0", Turkish),
            DateText = first is null ? "Tarih yakında" : FormatSession(first),
            FirstStart = first?.StartDate,
            SessionCountText = sessions.Count > 1 ? $"{sessions.Count} {(isCourse ? "ders" : "oturum")}" : null,
            Sessions = sessions.Select(FormatSession).ToList(),
            Cover = CoverImageViewModel.From(entity.ImageUrl, entity.ImageContain, entity.ImageFocus, entity.Title),
            IsCancelled = entity.IsCancelled,
            Capacity = entity.Capacity,
            SpotsLeft = entity.Capacity is null ? null : Math.Max(0, entity.Capacity.Value - confirmedCount)
        };
    }

    private static string FormatSession(WorkshopSessionDto s)
    {
        return $"{s.StartDate.ToString("d MMMM dddd", Turkish)} · {s.StartDate:HH\\:mm}–{s.EndDate:HH\\:mm}";
    }

    /// <summary>Atölye numarasına göre sırayla renk verir; kart ve detay sayfası aynı rengi kullanır.</summary>
    public static string ColorFor(int id)
    {
        return Colors[Math.Abs(id - 1) % Colors.Length];
    }
}
