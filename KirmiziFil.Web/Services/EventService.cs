using KirmiziFil.Web.Entities;
using KirmiziFil.Web.Repositories;
using KirmiziFil.Web.ViewModels;
using Microsoft.EntityFrameworkCore;

namespace KirmiziFil.Web.Services;

public class EventService : IEventService
{
    private readonly IEventRepository _eventRepository;

    public EventService(IEventRepository eventRepository)
    {
        _eventRepository = eventRepository;
    }

    public Task<IReadOnlyList<Event>> GetUpcomingEventsAsync(int count, string? category = null)
    {
        return _eventRepository.GetUpcomingAsync(DateTime.Now, count, category);
    }

    public Task<Event?> GetBySlugAsync(string slug)
    {
        return _eventRepository.GetBySlugAsync(slug);
    }

    public Task<Dictionary<int, int>> GetConfirmedCountsAsync(IEnumerable<int> eventIds)
    {
        return _eventRepository.GetConfirmedCountsAsync(eventIds);
    }

    public bool IsRegistrationOpen(Event ev)
    {
        return ev.Participation != ParticipationType.None
            && ev.StartDate > DateTime.Now;
    }

    public async Task<RegistrationResult> RegisterAsync(Event ev, RegistrationFormModel form)
    {
        if (!IsRegistrationOpen(ev))
        {
            return RegistrationResult.Closed;
        }

        var email = form.Email.Trim().ToLowerInvariant();

        if (await _eventRepository.HasActiveRegistrationAsync(ev.Id, email))
        {
            return RegistrationResult.AlreadyRegistered;
        }

        var registration = new EventRegistration
        {
            EventId = ev.Id,
            FullName = form.FullName.Trim(),
            Email = email,
            Phone = string.IsNullOrWhiteSpace(form.Phone) ? null : form.Phone.Trim(),
            Note = string.IsNullOrWhiteSpace(form.Note) ? null : form.Note.Trim(),
            ConsentGivenAt = DateTime.Now
        };

        var capacity = ev.Participation == ParticipationType.Registration ? ev.Capacity : null;

        try
        {
            var status = await _eventRepository.AddRegistrationAsync(registration, capacity);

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
}
