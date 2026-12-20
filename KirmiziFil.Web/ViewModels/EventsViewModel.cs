using System.Globalization;
using KirmiziFil.Dto;

namespace KirmiziFil.Web.ViewModels;

public class EventsViewModel
{
    public string Title { get; set; } = "Yaklaşan Etkinlikler";
    public string EmptyMessage { get; set; } = "Şu an planlanmış bir etkinlik yok. Yakında yenileri eklenecek!";
    public string AllEventsUrl { get; set; } = "#";
    public List<EventItem> Events { get; set; } = new();
}

public class EventItem
{
    private static CultureInfo Turkish => KirmiziFil.Web.Localization.SiteCulture.Dates;

    public string Day { get; set; } = "";
    public string Month { get; set; } = "";
    public string Title { get; set; } = "";
    public string DayOfWeek { get; set; } = "";
    public string Time { get; set; } = "";
    public string Url { get; set; } = "#";

    public static EventItem FromDto(EventDto dto)
    {
        return Create(dto.DisplayTitle, dto.StartDate, $"/etkinlikler/{dto.Slug}");
    }

    /// <summary>Ana sayfadaki "Yaklaşan Atölyeler" için: ilk oturumun tarihi gösterilir.</summary>
    public static EventItem FromWorkshop(WorkshopDto workshop)
    {
        var start = workshop.Sessions.Count > 0
            ? workshop.Sessions.Min(s => s.StartDate)
            : DateTime.MinValue;

        return Create(workshop.DisplayTitle, start, ActivityKinds.PublicPath(workshop.Kind, workshop.Slug));
    }

    private static EventItem Create(string title, DateTime start, string url)
    {
        return new EventItem
        {
            Day = start.ToString("dd", Turkish),
            Month = start.ToString("MMM", Turkish).ToUpper(Turkish),
            Title = title,
            DayOfWeek = start.ToString("dddd", Turkish),
            Time = start.ToString("HH:mm", Turkish),
            Url = url
        };
    }
}
