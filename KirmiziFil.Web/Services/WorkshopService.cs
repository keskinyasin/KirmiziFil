using KirmiziFil.Web.Entities;
using KirmiziFil.Web.Repositories;
using KirmiziFil.Web.ViewModels;
using Microsoft.EntityFrameworkCore;

namespace KirmiziFil.Web.Services;

public class WorkshopService : IWorkshopService
{
    private readonly IWorkshopRepository _workshopRepository;

    public WorkshopService(IWorkshopRepository workshopRepository)
    {
        _workshopRepository = workshopRepository;
    }

    public Task<IReadOnlyList<Workshop>> GetOpenWorkshopsAsync()
    {
        return _workshopRepository.GetOpenAsync(DateTime.Now);
    }

    public Task<Workshop?> GetBySlugAsync(string slug)
    {
        return _workshopRepository.GetBySlugAsync(slug);
    }

    public Task<Dictionary<int, int>> GetConfirmedCountsAsync(IEnumerable<int> workshopIds)
    {
        return _workshopRepository.GetConfirmedCountsAsync(workshopIds);
    }

    /// <summary>Kayıt, ilk oturum başlayana kadar açıktır.</summary>
    public bool IsRegistrationOpen(Workshop workshop)
    {
        return workshop.Sessions.Count > 0
            && workshop.Sessions.Min(s => s.StartDate) > DateTime.Now;
    }

    public async Task<WorkshopRegistrationResult> RegisterAsync(Workshop workshop, WorkshopRegistrationFormModel form)
    {
        if (!IsRegistrationOpen(workshop))
        {
            return WorkshopRegistrationResult.Closed;
        }

        var email = form.Email.Trim().ToLowerInvariant();

        if (await _workshopRepository.HasActiveRegistrationAsync(workshop.Id, email))
        {
            return WorkshopRegistrationResult.AlreadyRegistered;
        }

        var registration = new WorkshopRegistration
        {
            WorkshopId = workshop.Id,
            FullName = form.FullName.Trim(),
            Email = email,
            Phone = string.IsNullOrWhiteSpace(form.Phone) ? null : form.Phone.Trim(),
            Note = string.IsNullOrWhiteSpace(form.Note) ? null : form.Note.Trim(),
            ConsentGivenAt = DateTime.Now
        };

        try
        {
            var status = await _workshopRepository.AddRegistrationAsync(registration, workshop.Capacity);

            return status == WorkshopRegistrationStatus.Confirmed
                ? WorkshopRegistrationResult.Confirmed
                : WorkshopRegistrationResult.Waitlisted;
        }
        catch (DbUpdateException)
        {
            // Aynı anda gelen çift kayıt benzersiz indekse takıldı
            return WorkshopRegistrationResult.AlreadyRegistered;
        }
    }
}
