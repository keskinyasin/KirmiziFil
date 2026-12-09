using System.Globalization;
using System.Text;
using KirmiziFil.Business.Content;
using KirmiziFil.DataAccess.Repositories;
using KirmiziFil.Dto;
using KirmiziFil.Entities;

namespace KirmiziFil.Business.Services;

/// <summary>Sitedeki /program ve paneldeki takvim: atölye oturumları, kurs dersleri ve etkinlikler.</summary>
public interface ICalendarService
{
    /// <summary>[from, to) aralığındaki buluşmalar, tarihe göre sıralı. includeUnpublished: panel (taslaklar dahil).</summary>
    Task<List<CalendarEntryDto>> GetEntriesAsync(DateTime from, DateTime to, bool includeUnpublished);

    /// <summary>"Takvime ekle" için iCalendar (.ics) dosyası; kurslarda tüm dersler. kind: atolye, kurs, etkinlik.</summary>
    Task<(string FileName, string Content)?> GetIcsAsync(string kind, string slug, string siteUrl);
}

public class CalendarService : ICalendarService
{
    private static readonly CultureInfo Turkish = new("tr-TR");

    private readonly ICalendarRepository _calendar;
    private readonly IWorkshopRepository _workshops;
    private readonly IEventRepository _events;

    public CalendarService(ICalendarRepository calendar, IWorkshopRepository workshops, IEventRepository events)
    {
        _calendar = calendar;
        _workshops = workshops;
        _events = events;
    }

    public async Task<List<CalendarEntryDto>> GetEntriesAsync(DateTime from, DateTime to, bool includeUnpublished)
    {
        var now = DateTime.Now;
        var publishedOnly = !includeUnpublished;
        var workshops = await _calendar.GetWorkshopsAsync(from, to, publishedOnly);
        var events = await _calendar.GetEventsAsync(from, to, publishedOnly);
        var workshopCounts = await _workshops.GetRegistrationCountsAsync(workshops.Select(w => w.Id));
        var eventCounts = await _events.GetRegistrationCountsAsync(events.Select(e => e.Id));
        var entries = new List<CalendarEntryDto>();

        foreach (var w in workshops)
        {
            var sessions = w.Sessions.OrderBy(s => s.StartDate).ToList();
            var counts = workshopCounts.GetValueOrDefault(w.Id);
            var isCourse = w.Kind == WorkshopKind.Course;
            var needsDecision = includeUnpublished && ActivityRules.NeedsDecision(w, sessions.FirstOrDefault()?.StartDate, counts.Confirmed, now);

            for (var i = 0; i < sessions.Count; i++)
            {
                var s = sessions[i];

                if (s.StartDate < from || s.StartDate >= to)
                {
                    continue;
                }

                entries.Add(new CalendarEntryDto
                {
                    Kind = isCourse ? CalendarKind.Course : CalendarKind.Workshop,
                    Target = RegistrationTarget.Workshop,
                    ActivityId = w.Id,
                    SessionId = s.Id,
                    Title = w.Title,
                    Slug = w.Slug,
                    Start = s.StartDate,
                    End = s.EndDate,
                    Location = w.Location,
                    PublicPath = ActivityKinds.PublicPath(w.Kind, w.Slug),
                    AdminSlug = ActivityKinds.AdminSlug(RegistrationTarget.Workshop, isCourse),
                    Lesson = sessions.Count > 1 ? i + 1 : null,
                    LessonCount = sessions.Count,
                    Topic = s.Topic,
                    IsCancelled = w.CancelledAt is not null,
                    State = ReviewWorkflow.StateOf(w),
                    HasRegistration = true,
                    Capacity = w.Capacity,
                    Confirmed = counts.Confirmed,
                    Waitlisted = counts.Waitlisted,
                    IsFree = w.Price <= 0,
                    NeedsDecision = needsDecision
                });
            }
        }

        foreach (var e in events)
        {
            var counts = eventCounts.GetValueOrDefault(e.Id);

            entries.Add(new CalendarEntryDto
            {
                Kind = (e.Category ?? "").Contains("repair", StringComparison.OrdinalIgnoreCase) ? CalendarKind.Repair : CalendarKind.Event,
                Target = RegistrationTarget.Event,
                ActivityId = e.Id,
                Title = e.Title,
                Slug = e.Slug,
                Start = e.StartDate,
                End = e.EndDate,
                Location = e.Location,
                PublicPath = "/etkinlikler/" + e.Slug,
                AdminSlug = ActivityKinds.AdminSlug(RegistrationTarget.Event, false),
                IsCancelled = e.CancelledAt is not null,
                State = ReviewWorkflow.StateOf(e),
                HasRegistration = e.Participation != ParticipationType.None,
                Capacity = e.Participation == ParticipationType.Registration ? e.Capacity : null,
                Confirmed = counts.Confirmed,
                Waitlisted = counts.Waitlisted,
                IsFree = e.Price <= 0,
                NeedsDecision = includeUnpublished && ActivityRules.NeedsDecision(e, e.StartDate, counts.Confirmed, now)
            });
        }

        return entries.OrderBy(x => x.Start).ThenBy(x => x.Title).ToList();
    }

    public async Task<(string FileName, string Content)?> GetIcsAsync(string kind, string slug, string siteUrl)
    {
        siteUrl = siteUrl.TrimEnd('/');
        var host = new Uri(siteUrl).Host;
        var items = new List<(string Uid, string Title, DateTime Start, DateTime? End, string? Location, string Description, string Url, bool Cancelled)>();
        string fileName;

        if (kind == "etkinlik")
        {
            var e = await _events.GetBySlugAsync(slug);

            if (e is null)
            {
                return null;
            }

            var url = $"{siteUrl}/etkinlikler/{e.Slug}";
            items.Add(($"event-{e.Id}@{host}", e.Title, e.StartDate, e.EndDate, e.Location, e.Summary, url, e.CancelledAt is not null));
            fileName = e.Slug;
        }
        else
        {
            var workshopKind = kind == "kurs" ? WorkshopKind.Course : WorkshopKind.Workshop;
            var w = await _workshops.GetBySlugAsync(slug, workshopKind);

            if (w is null)
            {
                return null;
            }

            var url = siteUrl + ActivityKinds.PublicPath(w.Kind, w.Slug);
            var sessions = w.Sessions.OrderBy(s => s.StartDate).ToList();

            for (var i = 0; i < sessions.Count; i++)
            {
                var s = sessions[i];
                var title = sessions.Count > 1 ? $"{w.Title} · {i + 1}. {(w.Kind == WorkshopKind.Course ? "ders" : "buluşma")}" : w.Title;
                var description = string.IsNullOrWhiteSpace(s.Topic) ? w.Summary : $"{s.Topic}\n\n{w.Summary}";
                items.Add(($"session-{s.Id}@{host}", title, s.StartDate, s.EndDate, w.Location, description, url, w.CancelledAt is not null));
            }

            fileName = w.Slug;
        }

        var ics = new StringBuilder();
        Line(ics, "BEGIN:VCALENDAR");
        Line(ics, "VERSION:2.0");
        Line(ics, "PRODID:-//Kirmizi Fil//Takvim//TR");
        Line(ics, "CALSCALE:GREGORIAN");
        Line(ics, "METHOD:PUBLISH");

        // Türkiye 2016'dan beri yıl boyu UTC+3
        Line(ics, "BEGIN:VTIMEZONE");
        Line(ics, "TZID:Europe/Istanbul");
        Line(ics, "BEGIN:STANDARD");
        Line(ics, "DTSTART:19700101T000000");
        Line(ics, "TZOFFSETFROM:+0300");
        Line(ics, "TZOFFSETTO:+0300");
        Line(ics, "TZNAME:+03");
        Line(ics, "END:STANDARD");
        Line(ics, "END:VTIMEZONE");

        var stamp = DateTime.UtcNow.ToString("yyyyMMdd'T'HHmmss'Z'", CultureInfo.InvariantCulture);

        foreach (var item in items)
        {
            var end = item.End is DateTime e && e > item.Start ? e : item.Start.AddHours(2);

            Line(ics, "BEGIN:VEVENT");
            Line(ics, "UID:" + item.Uid);
            Line(ics, "DTSTAMP:" + stamp);
            Line(ics, "DTSTART;TZID=Europe/Istanbul:" + Local(item.Start));
            Line(ics, "DTEND;TZID=Europe/Istanbul:" + Local(end));
            Line(ics, "SUMMARY:" + Escape(item.Title));

            if (!string.IsNullOrWhiteSpace(item.Location))
            {
                Line(ics, "LOCATION:" + Escape(item.Location));
            }

            Line(ics, "DESCRIPTION:" + Escape($"{item.Description}\n\n{item.Url}".Trim()));
            Line(ics, "URL:" + item.Url);

            if (item.Cancelled)
            {
                Line(ics, "STATUS:CANCELLED");
            }

            // Başlamadan bir saat önce hatırlat
            Line(ics, "BEGIN:VALARM");
            Line(ics, "ACTION:DISPLAY");
            Line(ics, "DESCRIPTION:" + Escape(item.Title));
            Line(ics, "TRIGGER:-PT1H");
            Line(ics, "END:VALARM");

            Line(ics, "END:VEVENT");
        }

        Line(ics, "END:VCALENDAR");

        return ($"kirmizifil-{fileName}.ics", ics.ToString());
    }

    private static string Local(DateTime value) => value.ToString("yyyyMMdd'T'HHmmss", CultureInfo.InvariantCulture);

    private static string Escape(string value) => value
        .Replace("\\", "\\\\")
        .Replace(";", "\\;")
        .Replace(",", "\\,")
        .Replace("\r\n", "\\n")
        .Replace("\n", "\\n");

    /// <summary>iCalendar satırları en fazla 75 bayt; uzunlar bir boşlukla alt satıra katlanır.</summary>
    private static void Line(StringBuilder sb, string line)
    {
        var bytes = 0;
        var start = 0;

        for (var i = 0; i < line.Length; i++)
        {
            var size = Encoding.UTF8.GetByteCount(line.AsSpan(i, char.IsHighSurrogate(line[i]) && i + 1 < line.Length ? 2 : 1));

            if (bytes + size > (start == 0 ? 75 : 74))
            {
                sb.Append(line, start, i - start).Append("\r\n ");
                start = i;
                bytes = 0;
            }

            bytes += size;

            if (char.IsHighSurrogate(line[i]) && i + 1 < line.Length)
            {
                i++;
            }
        }

        sb.Append(line, start, line.Length - start).Append("\r\n");
    }
}
