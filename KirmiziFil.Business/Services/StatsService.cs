using KirmiziFil.DataAccess.Repositories;
using KirmiziFil.Dto;
using KirmiziFil.Entities;

namespace KirmiziFil.Business.Services;

/// <summary>İstatistik sayfası: kayıtlar, katılım, iptaller, buluşmalar, kurslar ve topluluk.</summary>
public interface IStatsService
{
    /// <summary>Son <paramref name="days"/> gün (bugün dahil) ve bir önceki eşit dönemle karşılaştırma.</summary>
    Task<ActivityStatsDto> GetAsync(int days);
}

public class StatsService : IStatsService
{
    private readonly IStatsRepository _stats;
    private readonly ICourseAttendanceService _courses;

    public StatsService(IStatsRepository stats, ICourseAttendanceService courses)
    {
        _stats = stats;
        _courses = courses;
    }

    public async Task<ActivityStatsDto> GetAsync(int days)
    {
        days = Math.Clamp(days, 1, 366);
        var now = DateTime.Now;
        var to = DateTime.Today.AddDays(1);
        var from = to.AddDays(-days);
        var prevFrom = from.AddDays(-days);

        var created = await _stats.GetRegistrationsCreatedAsync(from, to);
        var createdBefore = await _stats.GetRegistrationsCreatedAsync(prevFrom, from);
        var cancelled = await _stats.GetRegistrationsCancelledAsync(from, to);
        var cancelledBefore = await _stats.GetRegistrationsCancelledAsync(prevFrom, from);

        // Buluşmalar: dönem içinde başlayanlar (gelecek günler dahil değil; "yaklaşan" ayrıca sayılır)
        var activities = await _stats.GetActivitiesAsync(from, to.AddDays(days));
        var inPeriod = activities.Where(a => a.Start < to).ToList();
        var previous = await _stats.GetActivitiesAsync(prevFrom, from);
        var held = inPeriod.Where(a => a.CancelledAt is null && a.Start < now).ToList();
        var heldBefore = previous.Where(a => a.CancelledAt is null).ToList();

        var (present, absent) = await _stats.GetCourseAttendanceAsync(from, to);
        var (presentBefore, absentBefore) = await _stats.GetCourseAttendanceAsync(prevFrom, from);

        var suggestions = await _stats.GetSuggestionsAsync(from, to);
        var suggestionsBefore = await _stats.GetSuggestionsAsync(prevFrom, from);
        var repairs = await _stats.GetRepairRequestsAsync(from, to);
        var newsletter = await _stats.GetNewsletterAsync(from, to);
        var newsletterBefore = await _stats.GetNewsletterAsync(prevFrom, from);
        var reminders = await _stats.GetReminderChannelsAsync(from, to);

        var monthStart = new DateTime(DateTime.Today.Year, DateTime.Today.Month, 1).AddMonths(-11);
        var yearly = await _stats.GetRegistrationsCreatedAsync(monthStart, to);

        var dto = new ActivityStatsDto
        {
            Days = days,
            From = from,

            Registrations = new MetricDto(created.Count, createdBefore.Count),
            Cancellations = new MetricDto(cancelled.Count, cancelledBefore.Count),
            CancelledByVisitor = cancelled.Count(c => c.CancelledBy == RegistrationCancellers.Visitor),
            CancelledByPanel = cancelled.Count(c => c.CancelledBy == RegistrationCancellers.Panel),
            CancelledUnknown = cancelled.Count(c => c.CancelledBy is null),
            Waitlisted = created.Count(c => c.Status == RegistrationStatus.Waitlisted),

            AttendanceRate = new PercentMetricDto(
                Rate(held.Sum(a => a.AttendedYes) + present, held.Sum(a => a.AttendedYes + a.AttendedNo) + present + absent),
                Rate(heldBefore.Sum(a => a.AttendedYes) + presentBefore, heldBefore.Sum(a => a.AttendedYes + a.AttendedNo) + presentBefore + absentBefore)),

            Suggestions = new MetricDto(suggestions.Count, suggestionsBefore.Count),

            Monthly = Enumerable.Range(0, 12)
                .Select(i => monthStart.AddMonths(i))
                .Select(m => new MonthlyRegistrationsDto
                {
                    Month = m,
                    Workshop = yearly.Count(r => Same(r.CreatedAt, m) && !r.IsEvent && !r.IsCourse),
                    Course = yearly.Count(r => Same(r.CreatedAt, m) && r.IsCourse),
                    Event = yearly.Count(r => Same(r.CreatedAt, m) && r.IsEvent)
                })
                .ToList(),

            CourseAttendanceRate = Rate(present, present + absent),

            SuggestionTopics = suggestions.GroupBy(s => s.Topic).Select(g => (g.Key, g.Count())).OrderByDescending(x => x.Item2).ToList(),
            SuggestionStatuses = suggestions.GroupBy(s => s.Status).Select(g => (g.Key, g.Count())).OrderBy(x => x.Key).ToList(),
            SuggestionsUnread = await _stats.CountUnreadSuggestionsAsync(),

            RepairRequests = repairs.Count,
            RepairCategories = repairs.GroupBy(r => string.IsNullOrWhiteSpace(r.Category) ? "Diğer" : r.Category.Trim())
                .Select(g => (g.Key, g.Count())).OrderByDescending(x => x.Item2).Take(8).ToList(),
            RepairStatuses = repairs.GroupBy(r => r.Status).Select(g => (g.Key, g.Count())).OrderBy(x => x.Key).ToList(),

            NewsletterTotal = newsletter.Total,
            NewsletterNew = new MetricDto(newsletter.New, newsletterBefore.New),

            RemindersPush = reminders.GetValueOrDefault(ReminderChannels.Push),
            RemindersEmail = reminders.GetValueOrDefault(ReminderChannels.Email),
            RemindersNone = reminders.GetValueOrDefault(ReminderChannels.None)
        };

        // Kayıt sonuçları: dönemde yapılmış atölye ve etkinlikler (kurslarda ders ders yoklama ayrı)
        var simple = held.Where(a => !a.IsCourse && a.HasRegistration).ToList();
        dto.OutcomeAttended = simple.Sum(a => a.AttendedYes);
        dto.OutcomeAbsent = simple.Sum(a => a.AttendedNo);
        dto.OutcomeUnmarked = simple.Sum(a => a.Confirmed - a.AttendedYes - a.AttendedNo);
        dto.OutcomeCancelled = simple.Sum(a => a.Cancelled);

        dto.Kinds = new[] { CalendarKind.Workshop, CalendarKind.Course, CalendarKind.Event }
            .Select(k => new KindCountDto
            {
                Kind = k,
                Held = held.Count(a => KindOf(a) == k),
                Upcoming = activities.Count(a => KindOf(a) == k && a.CancelledAt is null && a.Start >= now && a.Start < to.AddDays(days)),
                Cancelled = inPeriod.Count(a => KindOf(a) == k && a.CancelledAt is not null)
            })
            .ToList();

        dto.CancelledForMinimum = inPeriod.Count(a => a.CancelledAt is not null && a.MinParticipants is int min && a.Confirmed < min);

        var withCapacity = held.Where(a => a.Capacity is > 0).ToList();
        dto.AverageFill = withCapacity.Count == 0
            ? null
            : (int)Math.Round(withCapacity.Average(a => Math.Min(1.0, a.Confirmed / (double)a.Capacity!.Value)) * 100);

        dto.Top = inPeriod
            .Where(a => a.CancelledAt is null && a.HasRegistration)
            .OrderByDescending(a => a.Confirmed + a.Waitlisted)
            .ThenBy(a => a.Start)
            .Take(5)
            .Select(a => new TopActivityDto
            {
                Kind = KindOf(a),
                Id = a.Id,
                Title = a.Title,
                Start = a.Start,
                Confirmed = a.Confirmed,
                Waitlisted = a.Waitlisted,
                Capacity = a.Capacity
            })
            .ToList();

        // Sertifikalar: dönemde biten, sertifikalı kurslar
        foreach (var course in inPeriod.Concat(previous).Where(a => a.IsCourse && a.CertificateEnabled && a.CancelledAt is null
                     && a.End >= from && a.End < to && a.End < now).DistinctBy(a => a.Id))
        {
            dto.CoursesFinished++;
            var (certificates, _) = await _courses.GetCertificatesAsync(course.Id);
            dto.Certificates += certificates.Count;
        }

        return dto;
    }

    private static int? Rate(int part, int total) => total == 0 ? null : (int)Math.Round(part * 100.0 / total);

    private static bool Same(DateTime date, DateTime month) => date.Year == month.Year && date.Month == month.Month;

    private static CalendarKind KindOf(ActivityRow a) =>
        a.IsEvent ? CalendarKind.Event : a.IsCourse ? CalendarKind.Course : CalendarKind.Workshop;
}
