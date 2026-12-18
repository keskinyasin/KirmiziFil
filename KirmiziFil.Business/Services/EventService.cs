using System.Globalization;
using KirmiziFil.Business.Mapping;
using KirmiziFil.Business.Notifications;
using KirmiziFil.DataAccess.Repositories;
using KirmiziFil.Dto;
using KirmiziFil.Entities;
using Microsoft.EntityFrameworkCore;

namespace KirmiziFil.Business.Services;

public class EventService : IEventService
{
    private readonly IEventRepository _eventRepository;
    private readonly INotificationService _notifications;
    private readonly INotificationCenter _center;
    private readonly IPaymentService _payments;

    public EventService(IEventRepository eventRepository, INotificationService notifications, INotificationCenter center,
        IPaymentService payments)
    {
        _eventRepository = eventRepository;
        _notifications = notifications;
        _center = center;
        _payments = payments;
    }

    public async Task<IReadOnlyList<EventDto>> GetUpcomingEventsAsync(int count, string? category = null)
    {
        var events = await _eventRepository.GetUpcomingAsync(DateTime.Now, count, category);
        var counts = await _eventRepository.GetConfirmedCountsAsync(events.Select(e => e.Id));

        return events
            .Select(e => e.ToDto(counts.GetValueOrDefault(e.Id), IsRegistrationOpen(e)))
            .ToList();
    }

    public async Task<EventDto?> GetBySlugAsync(string slug)
    {
        var ev = await _eventRepository.GetBySlugAsync(slug);

        if (ev is null)
        {
            return null;
        }

        var counts = await _eventRepository.GetConfirmedCountsAsync([ev.Id]);

        return ev.ToDto(counts.GetValueOrDefault(ev.Id), IsRegistrationOpen(ev));
    }

    public async Task<RegistrationResult> RegisterAsync(string slug, RegistrationRequestDto request)
    {
        var ev = await _eventRepository.GetBySlugAsync(slug);

        if (ev is null || !IsRegistrationOpen(ev))
        {
            return RegistrationResult.Closed;
        }

        var email = request.Email.Trim().ToLowerInvariant();

        if (await _eventRepository.HasActiveRegistrationAsync(ev.Id, email))
        {
            return RegistrationResult.AlreadyRegistered;
        }

        var registration = new EventRegistration
        {
            EventId = ev.Id,
            FullName = request.FullName.Trim(),
            Email = email,
            Phone = string.IsNullOrWhiteSpace(request.Phone) ? null : request.Phone.Trim(),
            Note = string.IsNullOrWhiteSpace(request.Note) ? null : request.Note.Trim(),
            ConsentGivenAt = DateTime.Now,
            Language = CultureInfo.CurrentUICulture.TwoLetterISOLanguageName == RegistrationLanguages.English ? RegistrationLanguages.English : null,
            DepositAmount = ev.DepositAmount > 0 ? ev.DepositAmount : null,
            DepositTermsAcceptedAt = ev.DepositAmount > 0 && request.DepositTermsAccepted ? DateTime.Now : null
        };

        var capacity = ev.Participation == ParticipationType.Registration ? ev.Capacity : null;

        try
        {
            var status = await _eventRepository.AddRegistrationAsync(registration, capacity);

            var activity = new ActivityInfo(RegistrationTarget.Event, ev.Id, ev.Title, "/etkinlikler/" + ev.Slug, ev.StartDate, ev.Location);

            await _payments.StartAsync(activity, new[] { registration });
            await _notifications.RegistrationCreatedAsync(activity, registration);
            await _center.NotifyAsync(NotificationRequests.NewRegistration(activity, registration));

            return status == RegistrationStatus.Confirmed
                ? RegistrationResult.Confirmed
                : RegistrationResult.Waitlisted;
        }
        catch (DbUpdateException)
        {
            // Aynı anda gelen çift kayıt benzersiz indekse takıldı
            return RegistrationResult.AlreadyRegistered;
        }
    }

    /// <summary>Etkinlik başlamadıysa ve katılım için form gerekiyorsa kayıt açıktır.</summary>
    private static bool IsRegistrationOpen(Event ev)
    {
        return ev.CancelledAt is null
            && ev.Participation != ParticipationType.None
            && ev.StartDate > DateTime.Now;
    }
}
