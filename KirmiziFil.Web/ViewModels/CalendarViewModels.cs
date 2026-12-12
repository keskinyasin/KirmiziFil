using System.Globalization;
using KirmiziFil.Dto;

namespace KirmiziFil.Web.ViewModels;

/// <summary>Aylık takvim (sitede /takvim, panelde /admin/takvim): ızgara, gün listesi, filtre.</summary>
public class CalendarMonthViewModel
{
    private static CultureInfo Turkish => KirmiziFil.Web.Localization.SiteCulture.Dates;

    public int Year { get; init; }
    public int Month { get; init; }

    /// <summary>"ay" ya da "liste".</summary>
    public string View { get; init; } = "ay";

    public CalendarKind? Filter { get; init; }

    /// <summary>Filtrede gösterilecek türler (panelde izne göre).</summary>
    public IReadOnlyList<CalendarKind> Kinds { get; init; } = CalendarKinds.All;

    public bool IsAdmin { get; init; }

    /// <summary>Sayfanın adresi, örn. "/takvim" ya da "/admin/takvim".</summary>
    public string BasePath { get; init; } = "/takvim";

    /// <summary>Panel: bir güne eklenebilecek türler (ad, "/admin/atolyeler/yeni").</summary>
    public IReadOnlyList<(string Text, string Path)> NewLinks { get; init; } = [];

    public List<CalendarWeek> Weeks { get; init; } = new();

    /// <summary>Takvim aboneliği adresi (https). Panelde kişiye özel; yoksa boş.</summary>
    public string? FeedUrl { get; init; }

    /// <summary>Apple Takvim / Outlook için webcal:// adresi.</summary>
    public string? WebcalUrl => FeedUrl is null ? null : "webcal://" + FeedUrl[(FeedUrl.IndexOf("://", StringComparison.Ordinal) + 3)..];

    /// <summary>Google Takvim'de "bu takvime abone ol" sayfası.</summary>
    public string? GoogleSubscribeUrl => WebcalUrl is null ? null : "https://calendar.google.com/calendar/render?cid=" + Uri.EscapeDataString(WebcalUrl);

    /// <summary>Ayın günleri (gün listesi için), boş günler dahil.</summary>
    public List<CalendarDay> Days => Weeks.SelectMany(w => w.Days).Where(d => d.InMonth).ToList();

    public string Title => new DateTime(Year, Month, 1).ToString("MMMM yyyy", Turkish);

    public bool HasEntries => Days.Any(d => d.Entries.Count > 0);

    public string Url(int? year = null, int? month = null, string? view = null, CalendarKind? filter = null, bool clearFilter = false)
    {
        var query = new List<string>
        {
            $"ay={year ?? Year:D4}-{month ?? Month:D2}"
        };

        var v = view ?? View;
        if (v != "ay") query.Add("gorunum=" + v);

        var f = clearFilter ? null : filter ?? Filter;
        if (f is CalendarKind k) query.Add("tur=" + CalendarKinds.Slug(k));

        return BasePath + "?" + string.Join("&", query);
    }

    public string PrevUrl => Month == 1 ? Url(Year - 1, 12) : Url(Year, Month - 1);
    public string NextUrl => Month == 12 ? Url(Year + 1, 1) : Url(Year, Month + 1);
    public string TodayUrl => Url(DateTime.Today.Year, DateTime.Today.Month);

    public static string Time(CalendarEntryDto e) =>
        e.End is DateTime end && end > e.Start && end.Date == e.Start.Date
            ? $"{e.Start:HH\\:mm}–{end:HH\\:mm}"
            : e.Start.ToString("HH\\:mm");

    public static string DayTitle(DateTime date) => date.ToString("d MMMM dddd", Turkish);

    public static string WeekdayShort(int index) => new[] { "Pzt", "Sal", "Çar", "Per", "Cum", "Cmt", "Paz" }[index];

    /// <summary>Google Takvim'e bu buluşmayı ekleme bağlantısı.</summary>
    public static string GoogleUrl(CalendarEntryDto e, string siteUrl)
    {
        var end = e.End is DateTime x && x > e.Start ? x : e.Start.AddHours(2);
        var details = $"{siteUrl.TrimEnd('/')}{e.PublicPath}";

        return "https://calendar.google.com/calendar/render?action=TEMPLATE"
            + "&text=" + Uri.EscapeDataString(e.DisplayTitle)
            + "&dates=" + e.Start.ToString("yyyyMMdd'T'HHmmss", CultureInfo.InvariantCulture) + "/" + end.ToString("yyyyMMdd'T'HHmmss", CultureInfo.InvariantCulture)
            + "&ctz=Europe/Istanbul"
            + "&details=" + Uri.EscapeDataString(details)
            + (string.IsNullOrWhiteSpace(e.Location) ? "" : "&location=" + Uri.EscapeDataString(e.Location));
    }

    /// <summary>.ics dosyası (kurslarda tüm dersler).</summary>
    public static string IcsUrl(CalendarEntryDto e) =>
        $"/takvim/ekle/{(e.Target == RegistrationTarget.Event ? "etkinlik" : e.Kind == CalendarKind.Course ? "kurs" : "atolye")}/{e.Slug}.ics";

    /// <summary>"2026-12" gibi bir değeri ay olarak okur; geçersizse bu ay.</summary>
    public static (int Year, int Month) ParseMonth(string? value)
    {
        if (!string.IsNullOrEmpty(value)
            && DateTime.TryParseExact(value, "yyyy-MM", CultureInfo.InvariantCulture, DateTimeStyles.None, out var d)
            && d.Year is >= 2020 and <= 2100)
        {
            return (d.Year, d.Month);
        }

        return (DateTime.Today.Year, DateTime.Today.Month);
    }

    /// <summary>Izgaranın ilk ve son günü (Pazartesi başlar, Pazar biter).</summary>
    public static (DateTime From, DateTime To) GridRange(int year, int month)
    {
        var first = new DateTime(year, month, 1);
        var start = first.AddDays(-(((int)first.DayOfWeek + 6) % 7));
        var last = first.AddMonths(1).AddDays(-1);
        var end = last.AddDays(6 - (((int)last.DayOfWeek + 6) % 7));
        return (start, end.AddDays(1));
    }

    public static List<CalendarWeek> BuildWeeks(int year, int month, IEnumerable<CalendarEntryDto> entries)
    {
        var (from, to) = GridRange(year, month);
        var byDay = entries.GroupBy(e => e.Start.Date).ToDictionary(g => g.Key, g => g.ToList());
        var weeks = new List<CalendarWeek>();

        for (var day = from; day < to; day = day.AddDays(7))
        {
            weeks.Add(new CalendarWeek
            {
                Days = Enumerable.Range(0, 7).Select(i =>
                {
                    var date = day.AddDays(i);
                    return new CalendarDay
                    {
                        Date = date,
                        InMonth = date.Month == month,
                        IsToday = date == DateTime.Today,
                        Entries = byDay.GetValueOrDefault(date) ?? new List<CalendarEntryDto>()
                    };
                }).ToList()
            });
        }

        return weeks;
    }
}

public class CalendarWeek
{
    public List<CalendarDay> Days { get; init; } = new();
}

public class CalendarDay
{
    public DateTime Date { get; init; }
    public bool InMonth { get; init; }
    public bool IsToday { get; init; }
    public List<CalendarEntryDto> Entries { get; init; } = new();

    public string Key => Date.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
}
