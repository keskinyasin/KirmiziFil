using System.Globalization;
using KirmiziFil.Business.Mapping;
using KirmiziFil.Business.Notifications;
using KirmiziFil.DataAccess.Repositories;
using KirmiziFil.Dto;
using KirmiziFil.Entities;
using Microsoft.EntityFrameworkCore;

namespace KirmiziFil.Business.Services;

public class WorkshopService : IWorkshopService
{
    private readonly IWorkshopRepository _workshopRepository;
    private readonly INotificationService _notifications;
    private readonly INotificationCenter _center;
    private readonly IPaymentService _payments;

    public WorkshopService(IWorkshopRepository workshopRepository, INotificationService notifications, INotificationCenter center,
        IPaymentService payments)
    {
        _workshopRepository = workshopRepository;
        _notifications = notifications;
        _center = center;
        _payments = payments;
    }

    public async Task<IReadOnlyList<WorkshopDto>> GetOpenWorkshopsAsync(WorkshopKind kind = WorkshopKind.Workshop)
    {
        var workshops = await _workshopRepository.GetOpenAsync(DateTime.Now, kind);
        var counts = await _workshopRepository.GetConfirmedCountsAsync(workshops.Select(w => w.Id));

        return workshops
            .Select(w => w.ToDto(counts.GetValueOrDefault(w.Id), IsRegistrationOpen(w)))
            .ToList();
    }

    public async Task<WorkshopDto?> GetBySlugAsync(string slug, WorkshopKind kind = WorkshopKind.Workshop)
    {
        var workshop = await _workshopRepository.GetBySlugAsync(slug, kind);

        if (workshop is null)
        {
            return null;
        }

        var counts = await _workshopRepository.GetConfirmedCountsAsync([workshop.Id]);

        return workshop.ToDto(counts.GetValueOrDefault(workshop.Id), IsRegistrationOpen(workshop));
    }

    public async Task<RegistrationResult> RegisterAsync(string slug, RegistrationRequestDto request, WorkshopKind kind = WorkshopKind.Workshop)
    {
        var workshop = await _workshopRepository.GetBySlugAsync(slug, kind);

        if (workshop is null || !IsRegistrationOpen(workshop))
        {
            return RegistrationResult.Closed;
        }

        var email = request.Email.Trim().ToLowerInvariant();

        if (await _workshopRepository.HasActiveRegistrationAsync(workshop.Id, email))
        {
            return RegistrationResult.AlreadyRegistered;
        }

        var registration = new WorkshopRegistration
        {
            WorkshopId = workshop.Id,
            FullName = request.FullName.Trim(),
            Email = email,
            Phone = string.IsNullOrWhiteSpace(request.Phone) ? null : request.Phone.Trim(),
            Note = string.IsNullOrWhiteSpace(request.Note) ? null : request.Note.Trim(),
            ConsentGivenAt = DateTime.Now,
            Language = CultureInfo.CurrentUICulture.TwoLetterISOLanguageName == RegistrationLanguages.English ? RegistrationLanguages.English : null,
            DepositAmount = workshop.DepositAmount > 0 ? workshop.DepositAmount : null,
            DepositTermsAcceptedAt = workshop.DepositAmount > 0 && request.DepositTermsAccepted ? DateTime.Now : null
        };

        try
        {
            var status = await _workshopRepository.AddRegistrationAsync(registration, workshop.Capacity);

            var activity = new ActivityInfo(RegistrationTarget.Workshop, workshop.Id, workshop.Title,
                ActivityKinds.PublicPath(workshop.Kind, workshop.Slug),
                workshop.Sessions.Min(s => s.StartDate), workshop.Location, workshop.Kind == WorkshopKind.Course);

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

    /// <summary>Kayıt, ilk oturum başlayana kadar açıktır.</summary>
    private static bool IsRegistrationOpen(Workshop workshop)
    {
        return workshop.CancelledAt is null
            && workshop.Sessions.Count > 0
            && workshop.Sessions.Min(s => s.StartDate) > DateTime.Now;
    }
}
