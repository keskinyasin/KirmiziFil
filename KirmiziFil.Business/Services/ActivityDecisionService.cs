using KirmiziFil.Business.Content;
using KirmiziFil.Business.Notifications;
using KirmiziFil.DataAccess.Repositories;
using KirmiziFil.Dto;
using KirmiziFil.Entities;
using Microsoft.AspNetCore.Identity;

namespace KirmiziFil.Business.Services;

public class ActivityDecisionService : IActivityDecisionService
{
    private readonly IWorkshopRepository _workshops;
    private readonly IEventRepository _events;
    private readonly INotificationService _notifications;
    private readonly UserManager<AppUser> _users;

    public ActivityDecisionService(
        IWorkshopRepository workshops,
        IEventRepository events,
        INotificationService notifications,
        UserManager<AppUser> users)
    {
        _workshops = workshops;
        _events = events;
        _notifications = notifications;
        _users = users;
    }

    public async Task<IReadOnlyList<ActivityDecisionDto>> GetDueAsync()
    {
        var now = DateTime.Now;
        var result = new List<ActivityDecisionDto>();

        var workshops = await _workshops.GetWithOpenMinimumRuleAsync();
        var workshopCounts = await _workshops.GetConfirmedCountsAsync(workshops.Select(w => w.Id));

        foreach (var w in workshops)
        {
            DateTime? start = w.Sessions.Count > 0 ? w.Sessions.Min(s => s.StartDate) : null;
            var confirmed = workshopCounts.GetValueOrDefault(w.Id);

            if (ActivityRules.NeedsDecision(w, start, confirmed, now))
            {
                var item = Create(RegistrationTarget.Workshop, w.Id, w.Title, w, start!.Value, confirmed);
                item.IsCourse = w.Kind == WorkshopKind.Course;
                result.Add(item);
            }
        }

        var events = await _events.GetWithOpenMinimumRuleAsync();
        var eventCounts = await _events.GetConfirmedCountsAsync(events.Select(e => e.Id));

        foreach (var e in events)
        {
            var confirmed = eventCounts.GetValueOrDefault(e.Id);

            if (ActivityRules.NeedsDecision(e, e.StartDate, confirmed, now))
            {
                result.Add(Create(RegistrationTarget.Event, e.Id, e.Title, e, e.StartDate, confirmed));
            }
        }

        return result.OrderBy(d => d.StartsAt).ToList();
    }

    public async Task<int> NotifyAdminsAsync()
    {
        var due = (await GetDueAsync()).Where(d => !d.AdminNotified).ToList();

        if (due.Count == 0)
        {
            return 0;
        }

        var admins = await _users.GetUsersInRoleAsync(AppRoles.Admin);
        var emails = admins
            .Where(a => !string.IsNullOrEmpty(a.Email) && !(a.LockoutEnd.HasValue && a.LockoutEnd.Value.Year >= 9999))
            .Select(a => a.Email!)
            .ToList();

        foreach (var d in due)
        {
            IActivity? entity = d.Target == RegistrationTarget.Workshop
                ? await _workshops.GetByIdAsync(d.Id)
                : await _events.GetByIdAsync(d.Id);

            if (entity is null)
            {
                continue;
            }

            var location = entity is Workshop w ? w.Location : ((Event)entity).Location;
            var path = entity is Workshop ws ? ActivityKinds.PublicPath(ws.Kind, ws.Slug) : "/etkinlikler/" + ((Event)entity).Slug;

            await _notifications.DecisionDueAsync(
                new ActivityInfo(d.Target, d.Id, d.Title, path, d.StartsAt, location, d.IsCourse),
                d.Confirmed, d.Minimum, emails);

            entity.DecisionNotifiedAt = DateTime.Now;

            if (d.Target == RegistrationTarget.Workshop)
            {
                await _workshops.SaveAsync();
            }
            else
            {
                await _events.SaveAsync();
            }
        }

        return due.Count;
    }

    private static ActivityDecisionDto Create(RegistrationTarget target, int id, string title, IActivity activity, DateTime start, int confirmed)
    {
        return new ActivityDecisionDto
        {
            Target = target,
            Id = id,
            Title = title,
            StartsAt = start,
            DecisionAt = ActivityRules.DecisionAt(activity, start)!.Value,
            Confirmed = confirmed,
            Minimum = activity.MinParticipants!.Value,
            AdminNotified = activity.DecisionNotifiedAt is not null
        };
    }
}
