using System.Globalization;
using KirmiziFil.Dto;
using KirmiziFil.Entities;

namespace KirmiziFil.Web.ViewModels;

public class EventIndexViewModel
{
    public PageHeroViewModel Hero { get; set; } = new();
    public List<EventMonthGroup> Months { get; set; } = new();
}

/// <summary>Etkinlik listesinde bir ayın başlığı ve o aydaki etkinlikler.</summary>
public class EventMonthGroup
{
    public string Title { get; set; } = "";
    public List<EventInfo> Events { get; set; } = new();
}

public class EventDetailViewModel
{
    public EventInfo Event { get; set; } = new();
    public RegistrationFormModel Form { get; set; } = new();
    public bool IsRegistrationOpen { get; set; }

    /// <summary>Son başarılı kaydın sonucu: "Confirmed" ya da "Waitlisted"</summary>
    public string? RegistrationResult { get; set; }

    /// <summary>Kayıt sonrası "hatırlatmayı telefona al" için imzalı belirteç.</summary>
    public string? ReminderToken { get; set; }

    /// <summary>Kayıttan sonra gösterilecek rezervasyon ödeme bilgisi (ödeme bekleniyorsa).</summary>
    public KirmiziFil.Dto.PaymentInfoDto? Payment { get; set; }
}

/// <summary>Kart ve detay sayfası için etkinliğin biçimlendirilmiş hâli.</summary>
public class EventInfo
{
    private static CultureInfo Turkish => KirmiziFil.Web.Localization.SiteCulture.Dates;
    private static CultureInfo Money => KirmiziFil.Web.Localization.SiteCulture.Money;
    private static string T(string text) => KirmiziFil.Web.Localization.SiteCulture.T(text);
    private static string F(string text, params object?[] args) => KirmiziFil.Web.Localization.SiteCulture.F(text, args);

    public int Id { get; set; }
    public string Title { get; set; } = "";

    /// <summary>Başlık satırlarıyla (panelde Enter ile bölündüyse); görünümde "title-lines" sınıfıyla alt satıra geçer.</summary>
    public string DisplayTitle { get; set; } = "";
    public string Slug { get; set; } = "";
    public string Url { get; set; } = "#";
    public string Color { get; set; } = "red";
    public string Summary { get; set; } = "";
    public string? Description { get; set; }
    public string? Location { get; set; }
    public string DateText { get; set; } = "";

    /// <summary>Gün(ler) tek satırda, örn. "9 / 16 / 23 / 30 Ocak Cumartesi" (paylaşım görseliyle aynı).</summary>
    public string DaysText { get; set; } = "";

    /// <summary>Örn. "Saat: 12.00–15.00".</summary>
    public string TimeText { get; set; } = "";
    public string PriceText { get; set; } = "";

    /// <summary>Örn. "3 × 1.300 TL taksit"; taksit yoksa null.</summary>
    public string? InstallmentText { get; set; }
    public bool IsFree { get; set; }
    public decimal Price { get; set; }

    /// <summary>Rezervasyon ücreti (yalnızca kayıt alınan etkinlikte; yoksa boş).</summary>
    public decimal? DepositAmount { get; set; }

    public ParticipationType Participation { get; set; }
    public int? Capacity { get; set; }
    public int? SpotsLeft { get; set; }
    public bool IsFull => SpotsLeft is <= 0;
    public CoverImageViewModel? Cover { get; set; }
    public bool IsCancelled { get; set; }

    /// <summary>Sitede EN seçili ama İngilizcesi yazılmamış: Türkçe metin "Türkçe" notuyla gösterilir.</summary>
    public bool IsTurkishOnly { get; set; }

    /// <summary>Kartta ve detayda gösterilen katılım bilgisi.</summary>
    public string ParticipationText => IsCancelled ? T("İptal edildi") : Participation switch
    {
        ParticipationType.None => T("Kayıt gerekmez"),
        ParticipationType.Rsvp => T("Kontenjan sınırsız"),
        _ => SpotsLeft switch
        {
            <= 0 => T("Dolu · bekleme listesi açık"),
            <= 3 => F("Son {0} yer", SpotsLeft),
            _ => F("{0} yer var", SpotsLeft)
        }
    };

    public static EventInfo FromDto(EventDto entity)
    {
        var confirmedCount = entity.ConfirmedCount;
        var start = entity.StartDate;
        var dateText = start.ToString("d MMMM dddd", Turkish) + " · " + start.ToString("HH:mm", Turkish);

        if (entity.EndDate is DateTime end)
        {
            dateText += "–" + end.ToString("HH:mm", Turkish);
        }

        var hasCapacity = entity.Participation == ParticipationType.Registration && entity.Capacity is not null;

        return new EventInfo
        {
            Id = entity.Id,
            Title = entity.Title,
            DisplayTitle = entity.DisplayTitle,
            IsTurkishOnly = entity.IsTurkishOnly,
            Slug = entity.Slug,
            Url = $"/etkinlikler/{entity.Slug}",
            Color = WorkshopInfo.ColorFor(entity.Id),
            Summary = entity.Summary,
            Description = entity.Description,
            Location = entity.Location,
            DateText = dateText,
            DaysText = entity.EndDate is DateTime last && last.Date != entity.StartDate.Date
                ? $"{ActivityDates.Day(entity.StartDate, KirmiziFil.Web.Localization.SiteCulture.IsEnglish)} – {ActivityDates.Day(last, KirmiziFil.Web.Localization.SiteCulture.IsEnglish)}"
                : ActivityDates.Day(entity.StartDate, KirmiziFil.Web.Localization.SiteCulture.IsEnglish),
            TimeText = ActivityDates.Times(new List<(DateTime, DateTime?)>
            {
                (entity.StartDate, entity.EndDate is DateTime sameDay && sameDay.Date == entity.StartDate.Date ? sameDay : null)
            }, KirmiziFil.Web.Localization.SiteCulture.IsEnglish),
            IsFree = entity.Price <= 0,
            PriceText = entity.Price <= 0 ? T("Ücretsiz") : MoneyFormat.Tl(entity.Price),
            InstallmentText = ActivityKinds.InstallmentText(entity.Price, entity.InstallmentCount, KirmiziFil.Web.Localization.SiteCulture.IsEnglish),
            Price = entity.Price,
            DepositAmount = entity.Participation == ParticipationType.Registration && entity.DepositAmount > 0 ? entity.DepositAmount : null,
            Participation = entity.Participation,
            Capacity = hasCapacity ? entity.Capacity : null,
            SpotsLeft = hasCapacity ? Math.Max(0, entity.Capacity!.Value - confirmedCount) : null,
            Cover = CoverImageViewModel.From(entity.ImageUrl, entity.ImageContain, entity.ImageFocus, entity.Title),
            IsCancelled = entity.IsCancelled
        };
    }
}
