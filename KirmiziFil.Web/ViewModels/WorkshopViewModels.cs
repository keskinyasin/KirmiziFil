using System.Globalization;
using KirmiziFil.Dto;

namespace KirmiziFil.Web.ViewModels;

public class WorkshopIndexViewModel
{
    private static CultureInfo Turkish => KirmiziFil.Web.Localization.SiteCulture.Dates;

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
            Title = g.Key == DateTime.MaxValue.Date ? KirmiziFil.Web.Localization.SiteCulture.T("Tarihi yakında") : g.Key.ToString("MMMM yyyy", Turkish),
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

    /// <summary>Kayıttan sonra gösterilecek rezervasyon ödeme bilgisi (ödeme bekleniyorsa).</summary>
    public KirmiziFil.Dto.PaymentInfoDto? Payment { get; set; }
}

/// <summary>Kart ve detay sayfası için atölyenin biçimlendirilmiş hâli.</summary>
public class WorkshopInfo
{
    private static CultureInfo Turkish => KirmiziFil.Web.Localization.SiteCulture.Dates;
    private static CultureInfo Money => KirmiziFil.Web.Localization.SiteCulture.Money;
    private static string T(string text) => KirmiziFil.Web.Localization.SiteCulture.T(text);
    private static string F(string text, params object?[] args) => KirmiziFil.Web.Localization.SiteCulture.F(text, args);
    private static readonly string[] Colors = ["red", "green", "yellow", "blue"];

    public int Id { get; set; }
    public string Title { get; set; } = "";

    /// <summary>Başlık satırlarıyla (panelde Enter ile bölündüyse); görünümde "title-lines" sınıfıyla alt satıra geçer.</summary>
    public string DisplayTitle { get; set; } = "";
    public string Slug { get; set; } = "";
    public string Url { get; set; } = "#";
    public string Color { get; set; } = "red";
    public string Summary { get; set; } = "";
    public string Description { get; set; } = "";
    public string? Instructor { get; set; }
    public string? Location { get; set; }
    public string PriceText { get; set; } = "";
    public bool IsFree { get; set; }
    public decimal Price { get; set; }

    /// <summary>Rezervasyon ücreti (yoksa boş).</summary>
    public decimal? DepositAmount { get; set; }

    public string DateText { get; set; } = "";

    /// <summary>Gün(ler) tek satırda, örn. "9 / 16 / 23 / 30 Ocak Cumartesi" (paylaşım görseliyle aynı).</summary>
    public string DaysText { get; set; } = "";

    /// <summary>Örn. "Saat: 12.00–15.00".</summary>
    public string TimeText { get; set; } = "";

    /// <summary>İlk oturumun başlangıcı (ay gruplaması için).</summary>
    public DateTime? FirstStart { get; set; }
    public string? SessionCountText { get; set; }
    public List<string> Sessions { get; set; } = new();
    public CoverImageViewModel? Cover { get; set; }

    public bool IsCancelled { get; set; }

    /// <summary>Sitede EN seçili ama İngilizcesi yazılmamış: Türkçe metin "Türkçe" notuyla gösterilir.</summary>
    public bool IsTurkishOnly { get; set; }

    // ---- Kurslarda

    public bool IsCourse { get; set; }
    public string? LevelText { get; set; }
    public string? AgeGroup { get; set; }
    public string? Prerequisites { get; set; }

    /// <summary>Örn. "3 × 1.300 TL taksit".</summary>
    public string? InstallmentText { get; set; }

    public string? PricingNote { get; set; }

    /// <summary>Ders programı: tarih ve konu.</summary>
    public List<(string When, string? Topic)> Lessons { get; set; } = new();

    /// <summary>null = sınırsız</summary>
    public int? Capacity { get; set; }

    /// <summary>null = sınırsız</summary>
    public int? SpotsLeft { get; set; }

    public bool IsFull => SpotsLeft is <= 0;

    public string SpotsText => IsCancelled ? T("İptal edildi") : SpotsLeft switch
    {
        null => T("Kontenjan sınırsız"),
        <= 0 => T("Dolu · bekleme listesi açık"),
        <= 3 => F("Son {0} yer", SpotsLeft),
        _ => F("{0} yer var", SpotsLeft)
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
            DisplayTitle = entity.DisplayTitle,
            IsTurkishOnly = entity.IsTurkishOnly,
            Slug = entity.Slug,
            Url = ActivityKinds.PublicPath(entity.Kind, entity.Slug),
            IsCourse = isCourse,
            LevelText = isCourse ? ActivityDates.Level(entity.Level, KirmiziFil.Web.Localization.SiteCulture.IsEnglish) : null,
            AgeGroup = entity.AgeGroup,
            Prerequisites = entity.Prerequisites,
            InstallmentText = ActivityKinds.InstallmentText(entity.Price, entity.InstallmentCount, KirmiziFil.Web.Localization.SiteCulture.IsEnglish),
            PricingNote = entity.PricingNote,
            Lessons = sessions.Select(s => (FormatSession(s), string.IsNullOrWhiteSpace(s.Topic) ? null : s.Topic)).ToList(),
            Color = ColorFor(entity.Id),
            Summary = entity.Summary,
            Description = entity.Description,
            Instructor = entity.Instructor,
            Location = entity.Location,
            IsFree = entity.Price <= 0,
            PriceText = entity.Price <= 0 ? T("Ücretsiz") : MoneyFormat.Tl(entity.Price),
            Price = entity.Price,
            DepositAmount = entity.DepositAmount > 0 ? entity.DepositAmount : null,
            DateText = first is null ? T("Tarih yakında") : FormatSession(first),
            DaysText = first is null ? T("Tarih yakında") : ActivityDates.Days(sessions.Select(s => s.StartDate).ToList(), KirmiziFil.Web.Localization.SiteCulture.IsEnglish),
            TimeText = first is null ? "" : ActivityDates.Times(sessions.Select(s => (s.StartDate, (DateTime?)s.EndDate)).ToList(), KirmiziFil.Web.Localization.SiteCulture.IsEnglish),
            FirstStart = first?.StartDate,
            SessionCountText = sessions.Count > 1 ? F(isCourse ? "{0} ders" : "{0} oturum", sessions.Count) : null,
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
