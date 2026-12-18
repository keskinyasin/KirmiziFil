using KirmiziFil.Entities;
using Microsoft.EntityFrameworkCore;

namespace KirmiziFil.DataAccess.Repositories;

/// <summary>Süresi geçen rezervasyon ücreti ödemesi.</summary>
public sealed record ExpiredPayment(bool IsEvent, int ActivityId, int RegistrationId);

public interface IPaymentRepository
{
    /// <summary>Onaylı, ödenmemiş ve son ödeme zamanı geçmiş kayıtlar.</summary>
    Task<List<ExpiredPayment>> GetExpiredAsync(DateTime now);

    /// <summary>Bu e-postayla bu buluşmadaki iptal edilmemiş kayıt.</summary>
    Task<IRegistration?> FindActiveAsync(bool isEvent, int activityId, string email);

    /// <summary>Takip edilen (değiştirilmiş) kayıtları kaydeder.</summary>
    Task SaveAsync();
}

public class PaymentRepository : IPaymentRepository
{
    private readonly AppDbContext _context;

    public PaymentRepository(AppDbContext context)
    {
        _context = context;
    }

    public async Task<List<ExpiredPayment>> GetExpiredAsync(DateTime now)
    {
        var workshops = await _context.WorkshopRegistrations.AsNoTracking()
            .Where(r => r.Status == RegistrationStatus.Confirmed && r.DepositAmount > 0 && r.PaidAt == null
                && r.PaymentDueAt != null && r.PaymentDueAt < now)
            .Select(r => new { r.WorkshopId, r.Id })
            .ToListAsync();

        var events = await _context.EventRegistrations.AsNoTracking()
            .Where(r => r.Status == RegistrationStatus.Confirmed && r.DepositAmount > 0 && r.PaidAt == null
                && r.PaymentDueAt != null && r.PaymentDueAt < now)
            .Select(r => new { r.EventId, r.Id })
            .ToListAsync();

        return workshops.Select(r => new ExpiredPayment(false, r.WorkshopId, r.Id))
            .Concat(events.Select(r => new ExpiredPayment(true, r.EventId, r.Id)))
            .ToList();
    }

    public async Task<IRegistration?> FindActiveAsync(bool isEvent, int activityId, string email)
    {
        var normalized = email.Trim().ToLowerInvariant();

        return isEvent
            ? await _context.EventRegistrations.AsNoTracking()
                .FirstOrDefaultAsync(r => r.EventId == activityId && r.Email == normalized && r.Status != RegistrationStatus.Cancelled)
            : await _context.WorkshopRegistrations.AsNoTracking()
                .FirstOrDefaultAsync(r => r.WorkshopId == activityId && r.Email == normalized && r.Status != RegistrationStatus.Cancelled);
    }

    public Task SaveAsync() => _context.SaveChangesAsync();
}
