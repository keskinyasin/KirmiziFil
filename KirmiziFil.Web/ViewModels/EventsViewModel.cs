using System.Globalization;
using KirmiziFil.Web.Entities;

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
    private static readonly CultureInfo Turkish = new("tr-TR");

    public string Day { get; set; } = "";
    public string Month { get; set; } = "";
    public string Title { get; set; } = "";
    public string DayOfWeek { get; set; } = "";
    public string Time { get; set; } = "";

    public static EventItem FromEntity(Event entity)
    {
        return new EventItem
        {
            Day = entity.StartDate.ToString("dd", Turkish),
            Month = entity.StartDate.ToString("MMM", Turkish).ToUpper(Turkish),
            Title = entity.Title,
            DayOfWeek = entity.StartDate.ToString("dddd", Turkish),
            Time = entity.StartDate.ToString("HH:mm", Turkish)
        };
    }
}
