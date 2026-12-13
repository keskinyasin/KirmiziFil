using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using KirmiziFil.Business.Content;
using KirmiziFil.Business.Localization;
using KirmiziFil.DataAccess.Repositories;
using KirmiziFil.Dto;
using KirmiziFil.Entities;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace KirmiziFil.Business.Services;

/// <summary>Sitedeki /takvim ve paneldeki takvim: atölye oturumları, kurs dersleri ve etkinlikler.</summary>
public interface ICalendarService
{
    /// <summary>[from, to) aralığındaki buluşmalar, tarihe göre sıralı. includeUnpublished: panel (taslaklar dahil).</summary>
    Task<List<CalendarEntryDto>> GetEntriesAsync(DateTime from, DateTime to, bool includeUnpublished);

    /// <summary>
    /// Verilen saatlerle çakışan başka atölye/kurs/etkinlik oturumları (taslaklar dahil, iptaller hariç).
    /// exclude: kaydedilen içeriğin kendisi. Bitişi olmayanlar 2 saat sayılır.
    /// </summary>
    Task<List<CalendarConflictDto>> FindConflictsAsync(IReadOnlyList<(DateTime Start, DateTime? End)> slots, RegistrationTarget? excludeTarget, int? excludeId);

    /// <summary>"Takvime ekle" için iCalendar (.ics) dosyası; kurslarda tüm dersler. kind: atolye, kurs, etkinlik.</summary>
    Task<(string FileName, string Content)?> GetIcsAsync(string kind, string slug, string siteUrl);

    /// <summary>Sitenin takvimine abonelik (yayındaki tüm buluşmalar; Google Takvim, Apple, Outlook).</summary>
    Task<string> GetFeedAsync(string siteUrl);

    /// <summary>Panel kullanıcısına özel abonelik: taslaklar ve kayıt sayılarıyla, izinli türler. Bağlantı geçersizse null.</summary>
    Task<string?> GetTeamFeedAsync(string token, string siteUrl);

    /// <summary>Kullanıcının abonelik anahtarı; yoksa ya da reset istenirse yenisi üretilir (eski bağlantı çalışmaz).</summary>
    Task<string> GetFeedTokenAsync(int userId, bool reset);

    Task<string?> FindFeedTokenAsync(int userId);

    /// <summary>Panel takvimi için [from, to) aralığındaki toplantılar.</summary>
    Task<List<CalendarEntryDto>> GetMeetingEntriesAsync(DateTime from, DateTime to);
}

public class CalendarService : ICalendarService
{
    private static readonly CultureInfo Turkish = new("tr-TR");

    private readonly ICalendarRepository _calendar;
    private readonly IWorkshopRepository _workshops;
    private readonly IEventRepository _events;
    private readonly UserManager<AppUser> _users;
    private readonly IMeetingRepository _meetings;

    public CalendarService(ICalendarRepository calendar, IWorkshopRepository workshops, IEventRepository events, UserManager<AppUser> users, IMeetingRepository meetings)
    {
        _meetings = meetings;
        _calendar = calendar;
        _workshops = workshops;
        _events = events;
        _users = users;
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
                    Title = ContentLang.Pick(w.Title, w.TitleEn),
                    Slug = w.Slug,
                    Start = s.StartDate,
                    End = s.EndDate,
                    Location = ContentLang.PickOptional(w.Location, w.LocationEn),
                    PublicPath = ActivityKinds.PublicPath(w.Kind, w.Slug),
                    AdminSlug = ActivityKinds.AdminSlug(RegistrationTarget.Workshop, isCourse),
                    Lesson = sessions.Count > 1 ? i + 1 : null,
                    LessonCount = sessions.Count,
                    Topic = ContentLang.PickOptional(s.Topic, s.TopicEn),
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
                Kind = EventCategories.IsRepair(e.Category) ? CalendarKind.Repair : CalendarKind.Event,
                Target = RegistrationTarget.Event,
                ActivityId = e.Id,
                Title = ContentLang.Pick(e.Title, e.TitleEn),
                Slug = e.Slug,
                Start = e.StartDate,
                End = e.EndDate,
                Location = ContentLang.PickOptional(e.Location, e.LocationEn),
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

    public async Task<List<CalendarConflictDto>> FindConflictsAsync(
        IReadOnlyList<(DateTime Start, DateTime? End)> slots, RegistrationTarget? excludeTarget, int? excludeId)
    {
        var ranges = slots
            .Select(s => (Start: s.Start, End: s.End is DateTime e && e > s.Start ? e : s.Start.AddHours(2)))
            .ToList();

        if (ranges.Count == 0)
        {
            return new List<CalendarConflictDto>();
        }

        // Etkinliğin bitişi boş olabilir: aramayı bir gün genişlet
        var from = ranges.Min(r => r.Start).AddDays(-1);
        var to = ranges.Max(r => r.End).AddDays(1);
        var entries = await GetEntriesAsync(from, to, includeUnpublished: true);
        var conflicts = new List<CalendarConflictDto>();

        foreach (var e in entries.Where(e => !e.IsCancelled))
        {
            if (e.Target == excludeTarget && e.ActivityId == excludeId)
            {
                continue;
            }

            var end = e.End is DateTime x && x > e.Start ? x : e.Start.AddHours(2);

            for (var i = 0; i < ranges.Count; i++)
            {
                if (e.Start < ranges[i].End && ranges[i].Start < end)
                {
                    conflicts.Add(new CalendarConflictDto
                    {
                        Kind = e.Kind,
                        Title = e.DisplayTitle,
                        Start = e.Start,
                        End = end,
                        Location = e.Location,
                        AdminPath = $"/admin/{e.AdminSlug}/{e.ActivityId}",
                        IsPublished = e.IsPublished,
                        OwnLesson = ranges.Count > 1 ? i + 1 : null
                    });
                    break;
                }
            }
        }

        return conflicts.OrderBy(c => c.Start).ToList();
    }

    public async Task<(string FileName, string Content)?> GetIcsAsync(string kind, string slug, string siteUrl)
    {
        siteUrl = siteUrl.TrimEnd('/');
        var host = new Uri(siteUrl).Host;
        var items = new List<IcsItem>();
        string fileName;

        if (kind == "etkinlik")
        {
            var e = await _events.GetBySlugAsync(slug);

            if (e is null)
            {
                return null;
            }

            var url = $"{siteUrl}/etkinlikler/{e.Slug}";
            items.Add(new IcsItem($"event-{e.Id}@{host}", ContentLang.Pick(e.Title, e.TitleEn), e.StartDate, e.EndDate,
                ContentLang.PickOptional(e.Location, e.LocationEn), ContentLang.Pick(e.Summary, e.SummaryEn), url, e.CancelledAt is not null));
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
                var name = ContentLang.Pick(w.Title, w.TitleEn);
                var summary = ContentLang.Pick(w.Summary, w.SummaryEn);
                var topic = ContentLang.PickOptional(s.Topic, s.TopicEn);
                var part = ContentLang.IsEnglish
                    ? (w.Kind == WorkshopKind.Course ? $"lesson {i + 1}" : $"session {i + 1}")
                    : $"{i + 1}. {(w.Kind == WorkshopKind.Course ? "ders" : "buluşma")}";
                var title = sessions.Count > 1 ? $"{name} · {part}" : name;
                var description = string.IsNullOrWhiteSpace(topic) ? summary : $"{topic}\n\n{summary}";
                items.Add(new IcsItem($"session-{s.Id}@{host}", title, s.StartDate, s.EndDate,
                    ContentLang.PickOptional(w.Location, w.LocationEn), description, url, w.CancelledAt is not null));
            }

            fileName = w.Slug;
        }

        return ($"kirmizifil-{fileName}.ics", BuildIcs(items, null, alarms: true));
    }

    // ---------------- Takvim aboneliği (Google Takvim, Apple, Outlook) ----------------

    public async Task<string> GetFeedAsync(string siteUrl)
    {
        siteUrl = siteUrl.TrimEnd('/');
        var host = new Uri(siteUrl).Host;
        var entries = await GetEntriesAsync(DateTime.Today.AddDays(-60), DateTime.Today.AddYears(1), includeUnpublished: false);

        var items = entries.Select(e => new IcsItem(
            Uid(e, host),
            e.DisplayTitle,
            e.Start,
            e.End,
            e.Location,
            e.Kind == CalendarKind.Course && !string.IsNullOrWhiteSpace(e.Topic) ? $"{e.KindName} · {e.Topic}" : e.KindName,
            siteUrl + e.PublicPath,
            e.IsCancelled));

        return BuildIcs(items, "Kırmızı Fil", alarms: false);
    }

    public async Task<string?> GetTeamFeedAsync(string token, string siteUrl)
    {
        if (string.IsNullOrWhiteSpace(token) || token.Length > 64)
        {
            return null;
        }

        var user = await _users.Users.FirstOrDefaultAsync(u => u.CalendarFeedToken == token);

        if (user is null || (user.LockoutEnd is DateTimeOffset end && end > DateTimeOffset.Now))
        {
            return null;
        }

        var isAdmin = await _users.IsInRoleAsync(user, AppRoles.Admin);
        bool Allowed(EditorPermissions p) => isAdmin || (user.Permissions & p) != 0;

        var kinds = new List<CalendarKind>();
        if (Allowed(EditorPermissions.Workshops)) kinds.Add(CalendarKind.Workshop);
        if (Allowed(EditorPermissions.Courses)) kinds.Add(CalendarKind.Course);
        if (Allowed(EditorPermissions.Events)) { kinds.Add(CalendarKind.Event); kinds.Add(CalendarKind.Repair); }

        siteUrl = siteUrl.TrimEnd('/');
        var host = new Uri(siteUrl).Host;
        var entries = (await GetEntriesAsync(DateTime.Today.AddDays(-60), DateTime.Today.AddYears(1), includeUnpublished: true))
            .Where(e => kinds.Contains(e.Kind));

        var items = entries.Select(e =>
        {
            var state = e.State switch
            {
                ContentState.Draft => "[Taslak] ",
                ContentState.PendingReview => "[Onay bekliyor] ",
                ContentState.ChangesRequested => "[Düzeltme] ",
                _ => ""
            };

            var counts = !e.HasRegistration ? "" : e.Capacity is int c ? $"{e.Confirmed}/{c} kayıt" : $"{e.Confirmed} kayıt";
            if (e.Waitlisted > 0) counts += $", {e.Waitlisted} bekliyor";
            if (e.NeedsDecision) counts += " · asgari katılımcıya ulaşılmadı";

            return new IcsItem(
                "team-" + Uid(e, host),
                state + e.DisplayTitle,
                e.Start,
                e.End,
                e.Location,
                string.Join("\n", new[] { e.KindName, counts }.Where(x => x.Length > 0)),
                $"{siteUrl}/admin/{e.AdminSlug}/{e.ActivityId}",
                e.IsCancelled);
        }).ToList();

        if (Allowed(EditorPermissions.Meetings))
        {
            var meetings = await GetMeetingEntriesAsync(DateTime.Today.AddDays(-60), DateTime.Today.AddYears(1));
            items.AddRange(meetings.Select(m => new IcsItem(
                $"team-meeting-{m.ActivityId}@{host}", m.Title, m.Start, m.End, m.Location, m.Topic ?? "Toplantı",
                siteUrl + m.AdminPath, false)));
        }

        return BuildIcs(items, "Kırmızı Fil · Ekip", alarms: false);
    }

    public async Task<string> GetFeedTokenAsync(int userId, bool reset)
    {
        var user = await _users.FindByIdAsync(userId.ToString())
                   ?? throw new InvalidOperationException("Kullanıcı bulunamadı.");

        if (reset || string.IsNullOrEmpty(user.CalendarFeedToken))
        {
            user.CalendarFeedToken = RandomNumberGenerator.GetHexString(40, lowercase: true);
            await _users.UpdateAsync(user);
        }

        return user.CalendarFeedToken!;
    }

    public async Task<List<CalendarEntryDto>> GetMeetingEntriesAsync(DateTime from, DateTime to)
    {
        return (await _meetings.GetBetweenAsync(from, to)).Select(m => new CalendarEntryDto
        {
            Kind = CalendarKind.Meeting,
            ActivityId = m.Id,
            Title = m.Title,
            Start = m.StartsAt,
            End = m.EndsAt,
            Location = m.Location,
            Topic = MeetingKinds.Name(m.Kind),
            State = ContentState.Published,
            AdminPath = $"/admin/toplantilar/{m.Id}"
        }).ToList();
    }

    public async Task<string?> FindFeedTokenAsync(int userId)
    {
        return (await _users.FindByIdAsync(userId.ToString()))?.CalendarFeedToken;
    }

    private static string Uid(CalendarEntryDto e, string host) =>
        e.Target == RegistrationTarget.Event ? $"event-{e.ActivityId}@{host}" : $"session-{e.SessionId}@{host}";

    private sealed record IcsItem(string Uid, string Title, DateTime Start, DateTime? End, string? Location, string Description, string Url, bool Cancelled);

    /// <param name="calendarName">Abonelikte takvimin adı (tek dosya indirmede boş).</param>
    /// <param name="alarms">Tek dosyada her buluşmaya 1 saat önce alarm; abonelikte kişinin kendi ayarı geçerli.</param>
    private static string BuildIcs(IEnumerable<IcsItem> items, string? calendarName, bool alarms)
    {
        var ics = new StringBuilder();
        Line(ics, "BEGIN:VCALENDAR");
        Line(ics, "VERSION:2.0");
        Line(ics, "PRODID:-//Kirmizi Fil//Takvim//TR");
        Line(ics, "CALSCALE:GREGORIAN");
        Line(ics, "METHOD:PUBLISH");

        if (calendarName is not null)
        {
            Line(ics, "X-WR-CALNAME:" + Escape(calendarName));
            Line(ics, "X-WR-TIMEZONE:Europe/Istanbul");

            // Takvim uygulamalarına "6 saatte bir yenile" önerisi (Google kendi aralığını kullanır)
            Line(ics, "REFRESH-INTERVAL;VALUE=DURATION:PT6H");
            Line(ics, "X-PUBLISHED-TTL:PT6H");
        }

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

            if (alarms)
            {
                // Başlamadan bir saat önce hatırlat
                Line(ics, "BEGIN:VALARM");
                Line(ics, "ACTION:DISPLAY");
                Line(ics, "DESCRIPTION:" + Escape(item.Title));
                Line(ics, "TRIGGER:-PT1H");
                Line(ics, "END:VALARM");
            }

            Line(ics, "END:VEVENT");
        }

        Line(ics, "END:VCALENDAR");
        return ics.ToString();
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
