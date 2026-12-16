using System.Globalization;
using KirmiziFil.Business.Notifications;
using KirmiziFil.DataAccess.Repositories;
using KirmiziFil.Dto;
using KirmiziFil.Entities;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace KirmiziFil.Business.Visitors;

/// <summary>
/// Kayıtlı ziyaretçilere hatırlatmalar:
/// • bir gün önce (atölye/kursta ilk buluşma, etkinlikte başlangıç),
/// • her buluşma / dersten bir saat önce.
/// Bildirime izin veren cihazına bildirim alır; izin yoksa ya da bildirim ulaşmazsa e-posta gider. Kimse iki kez almaz.
/// </summary>
public interface IReminderService
{
    /// <summary>Zamanı gelen hatırlatmaları gönderir; gönderilen sayısını döner.</summary>
    Task<int> RunAsync(DateTime now);
}

public class ReminderService : IReminderService
{
    private static readonly CultureInfo Turkish = new("tr-TR");
    private static readonly CultureInfo English = new("en-GB");

    // Gün hatırlatması: başlangıca 24 saat kala gönderilmeye başlar, son 3 saatte artık gönderilmez.
    private static readonly TimeSpan DayBefore = TimeSpan.FromHours(24);
    private static readonly TimeSpan DayLatest = TimeSpan.FromHours(3);

    // Saat hatırlatması: başlangıca 65–5 dakika kala (servis 5 dakikada bir çalışır).
    private static readonly TimeSpan HourBefore = TimeSpan.FromMinutes(65);
    private static readonly TimeSpan HourLatest = TimeSpan.FromMinutes(5);

    private readonly IVisitorRepository _visitors;
    private readonly IVisitorPushService _push;
    private readonly INotificationService _notifications;
    private readonly ILogger<ReminderService> _logger;

    public ReminderService(IVisitorRepository visitors, IVisitorPushService push, INotificationService notifications, ILogger<ReminderService> logger)
    {
        _visitors = visitors;
        _push = push;
        _notifications = notifications;
        _logger = logger;
    }

    private sealed record Due(IRegistration Registration, int SessionId, string Kind, DateTime StartsAt, int? Lesson, string? Topic, string? TopicEn = null);

    public async Task<int> RunAsync(DateTime now)
    {
        var sent = 0;

        foreach (var w in await _visitors.GetWorkshopsStartingAsync(now, now + DayBefore))
        {
            var sessions = w.Sessions.OrderBy(s => s.StartDate).ToList();
            var isCourse = w.Kind == WorkshopKind.Course;
            var registrations = w.Registrations.Where(r => r.Status == RegistrationStatus.Confirmed).ToList<IRegistration>();
            var done = await _visitors.GetSentRemindersAsync(false, registrations.Select(r => r.Id));
            var due = new List<Due>();

            foreach (var registration in registrations)
            {
                // Gün hatırlatması yalnızca ilk buluşma için
                var first = sessions[0];
                if (IsDayDue(now, first.StartDate, registration))
                {
                    due.Add(new Due(registration, first.Id, ReminderKinds.Day, first.StartDate, null, first.Topic, first.TopicEn));
                }

                for (var i = 0; i < sessions.Count; i++)
                {
                    if (IsHourDue(now, sessions[i].StartDate, registration))
                    {
                        due.Add(new Due(registration, sessions[i].Id, ReminderKinds.Hour, sessions[i].StartDate,
                            sessions.Count > 1 ? i + 1 : null, sessions[i].Topic, sessions[i].TopicEn));
                    }
                }
            }

            foreach (var d in due.Where(d => !done.Contains($"{d.Registration.Id}|{d.SessionId}|{d.Kind}")))
            {
                var activity = new ActivityInfo(RegistrationTarget.Workshop, w.Id, w.Title,
                    ActivityKinds.PublicPath(w.Kind, w.Slug), d.StartsAt, w.Location, isCourse);

                if (RegistrationLanguages.IsEnglish(d.Registration))
                {
                    activity = activity with { Title = Pick(w.TitleEn, w.Title), Location = PickOptional(w.LocationEn, w.Location) };
                }

                sent += await SendAsync(activity, d, now) ? 1 : 0;
            }
        }

        foreach (var e in await _visitors.GetEventsStartingAsync(now, now + DayBefore))
        {
            var registrations = e.Registrations.Where(r => r.Status == RegistrationStatus.Confirmed).ToList<IRegistration>();
            var done = await _visitors.GetSentRemindersAsync(true, registrations.Select(r => r.Id));
            var turkishActivity = new ActivityInfo(RegistrationTarget.Event, e.Id, e.Title, "/etkinlikler/" + e.Slug, e.StartDate, e.Location);
            var englishActivity = turkishActivity with { Title = Pick(e.TitleEn, e.Title), Location = PickOptional(e.LocationEn, e.Location) };

            foreach (var registration in registrations)
            {
                var activity = RegistrationLanguages.IsEnglish(registration) ? englishActivity : turkishActivity;

                foreach (var kind in new[] { ReminderKinds.Day, ReminderKinds.Hour })
                {
                    var isDue = kind == ReminderKinds.Day
                        ? IsDayDue(now, e.StartDate, registration)
                        : IsHourDue(now, e.StartDate, registration);

                    if (isDue && !done.Contains($"{registration.Id}|0|{kind}"))
                    {
                        sent += await SendAsync(activity, new Due(registration, 0, kind, e.StartDate, null, null), now) ? 1 : 0;
                    }
                }
            }
        }

        return sent;
    }

    /// <summary>Kayıt (ya da bekleme listesinden alınma) başlangıca 20 saatten az kala olduysa gün hatırlatması gereksiz.</summary>
    private static bool IsDayDue(DateTime now, DateTime start, IRegistration r)
    {
        var left = start - now;
        return left <= DayBefore && left > DayLatest && JoinedAt(r) <= start.AddHours(-20);
    }

    private static bool IsHourDue(DateTime now, DateTime start, IRegistration r)
    {
        var left = start - now;
        return left <= HourBefore && left > HourLatest && JoinedAt(r) <= start.AddHours(-2);
    }

    private static DateTime JoinedAt(IRegistration r) =>
        r.StatusChangedAt is DateTime changed && changed > r.CreatedAt ? changed : r.CreatedAt;

    private async Task<bool> SendAsync(ActivityInfo activity, Due d, DateTime now)
    {
        var (title, body, subject, intro) = RegistrationLanguages.IsEnglish(d.Registration)
            ? EnglishTexts(activity, d, now)
            : Texts(activity, d, now);
        var isEvent = activity.Target == RegistrationTarget.Event;
        var channel = ReminderChannels.None;

        try
        {
            if (!string.IsNullOrWhiteSpace(d.Registration.Email))
            {
                // Bildirim cihazda bekletilirse geç ulaşmasın: saat hatırlatması 50 dk, gün hatırlatması 12 saat geçerli.
                var ttl = d.Kind == ReminderKinds.Hour ? 50 * 60 : 12 * 60 * 60;
                var payload = new PushPayloadDto(title, body, activity.PublicPath, $"kf-{(isEvent ? "e" : "w")}{d.Registration.Id}-{d.SessionId}");

                if (await _push.SendAsync(isEvent, activity.Id, d.Registration.Email, payload, ttl))
                {
                    channel = ReminderChannels.Push;
                }
                else if (await _notifications.ReminderAsync(activity, d.Registration, subject, intro))
                {
                    channel = ReminderChannels.Email;
                }
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Hatırlatma gönderilemedi: kayıt {RegistrationId}, {Kind}", d.Registration.Id, d.Kind);
            return false; // kaydetme: bir sonraki çalışmada yeniden denensin
        }

        await _visitors.TryAddReminderLogAsync(new ReminderLog
        {
            IsEvent = isEvent,
            RegistrationId = d.Registration.Id,
            SessionId = d.SessionId,
            Kind = d.Kind,
            Channel = channel
        });

        return channel != ReminderChannels.None;
    }

    private static string Pick(string? english, string fallback) => string.IsNullOrWhiteSpace(english) ? fallback : english;

    private static string? PickOptional(string? english, string? fallback) => string.IsNullOrWhiteSpace(english) ? fallback : english;

    /// <summary>İngilizce kayıt olanlar için bildirim başlığı/metni ve e-posta konusu/giriş cümlesi.</summary>
    private static (string Title, string Body, string Subject, string Intro) EnglishTexts(ActivityInfo activity, Due d, DateTime now)
    {
        var time = d.StartsAt.ToString("HH:mm", English);
        var lesson = d.Lesson is int n ? (activity.IsCourse ? $"Lesson {n}" : $"Session {n}") : null;
        var titleWithLesson = lesson is null ? activity.Title : $"{activity.Title} · {lesson}";
        var topic = string.IsNullOrWhiteSpace(d.TopicEn) ? d.Topic : d.TopicEn;

        var bodyParts = new List<string> { "At " + time };
        if (!string.IsNullOrWhiteSpace(topic) && activity.IsCourse) bodyParts.Add(topic.Trim());
        if (!string.IsNullOrWhiteSpace(activity.Location)) bodyParts.Add(activity.Location.Trim());
        var body = string.Join(" · ", bodyParts);

        if (d.Kind == ReminderKinds.Day)
        {
            var isToday = d.StartsAt.Date == now.Date;
            var isTomorrow = d.StartsAt.Date == now.Date.AddDays(1);
            var day = isToday ? "Today" : isTomorrow ? "Tomorrow" : d.StartsAt.ToString("dddd d MMMM", English);
            var when = isToday ? "today" : isTomorrow ? "tomorrow" : "on " + day;
            var what = activity.IsCourse
                ? "the first lesson of the course you registered for is"
                : $"the {(activity.Target == RegistrationTarget.Event ? "event" : "workshop")} you registered for is";

            return ($"{day}: {activity.Title}",
                body,
                $"Reminder: {activity.Title} {when} at {time}",
                $"Just a reminder: {what} {when} at {time}. We look forward to seeing you!");
        }

        return ($"In 1 hour: {titleWithLesson}",
            body,
            $"In 1 hour: {titleWithLesson}",
            $"{titleWithLesson} starts in about an hour, at {time}. See you soon!");
    }

    /// <summary>Bildirim başlığı/metni ve e-posta konusu/giriş cümlesi.</summary>
    private static (string Title, string Body, string Subject, string Intro) Texts(ActivityInfo activity, Due d, DateTime now)
    {
        var time = d.StartsAt.ToString("HH:mm", Turkish);
        var lesson = d.Lesson is int n ? (activity.IsCourse ? $"{n}. ders" : $"{n}. buluşma") : null;
        var titleWithLesson = lesson is null ? activity.Title : $"{activity.Title} · {lesson}";

        var bodyParts = new List<string> { "Saat " + time };
        if (!string.IsNullOrWhiteSpace(d.Topic) && activity.IsCourse) bodyParts.Add(d.Topic.Trim());
        if (!string.IsNullOrWhiteSpace(activity.Location)) bodyParts.Add(activity.Location.Trim());
        var body = string.Join(" · ", bodyParts);

        if (d.Kind == ReminderKinds.Day)
        {
            var day = d.StartsAt.Date == now.Date ? "Bugün" : d.StartsAt.Date == now.Date.AddDays(1) ? "Yarın" : d.StartsAt.ToString("d MMMM dddd", Turkish);
            var what = activity.IsCourse ? "kursun ilk dersi" : activity.Noun;

            return ($"{day}: {activity.Title}",
                body,
                $"Hatırlatma: {activity.Title} {day.ToLower(Turkish)} {time}",
                $"Hatırlatmak istedik: kayıtlı olduğun {what} {day.ToLower(Turkish)} saat {time}. Seni bekliyoruz!");
        }

        return ($"1 saat sonra: {titleWithLesson}",
            body,
            $"1 saat sonra: {titleWithLesson}",
            $"{titleWithLesson} yaklaşık bir saat sonra, saat {time} itibarıyla başlıyor. Görüşmek üzere!");
    }
}

/// <summary>Hatırlatmaları 5 dakikada bir kontrol eder.</summary>
public class ReminderWorker : BackgroundService
{
    private static readonly TimeSpan Interval = TimeSpan.FromMinutes(5);

    private readonly IServiceScopeFactory _scopes;
    private readonly ILogger<ReminderWorker> _logger;

    public ReminderWorker(IServiceScopeFactory scopes, ILogger<ReminderWorker> logger)
    {
        _scopes = scopes;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        // Uygulama açılırken veritabanı hazırlığıyla çakışmasın.
        await Task.Delay(TimeSpan.FromSeconds(90), stoppingToken);

        using var timer = new PeriodicTimer(Interval);

        do
        {
            try
            {
                using var scope = _scopes.CreateScope();
                var count = await scope.ServiceProvider.GetRequiredService<IReminderService>().RunAsync(DateTime.Now);

                if (count > 0)
                {
                    _logger.LogInformation("{Count} hatırlatma gönderildi.", count);
                }
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                _logger.LogError(ex, "Hatırlatmalar kontrol edilirken hata oluştu.");
            }
        }
        while (await timer.WaitForNextTickAsync(stoppingToken));
    }
}
