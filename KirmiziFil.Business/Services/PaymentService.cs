using System.Globalization;
using KirmiziFil.Business.Notifications;
using KirmiziFil.DataAccess.Repositories;
using KirmiziFil.Dto;
using KirmiziFil.Entities;

namespace KirmiziFil.Business.Services;

/// <summary>
/// Rezervasyon ücreti (havale/EFT): kayıt onaylanınca ödeme süresini başlatır, kayda ait ödeme bilgisini üretir.
/// Ekip ödemeyi panelden "Ödendi" diye işaretler; süresi dolan ödenmemiş kayıtları PaymentExpiryService iptal eder.
/// </summary>
public interface IPaymentService
{
    Task<PaymentSettingsDto> GetSettingsAsync();

    /// <summary>
    /// Onaylı ve rezervasyon ücreti bekleyen kayıtlara (son ödeme zamanı yoksa) ödeme süresi verir ve kaydeder.
    /// Kayıt onaylandığı her yerde (yeni kayıt, bekleme listesinden alınma, elle ekleme, geri alma) e-postadan önce çağrılır.
    /// </summary>
    Task StartAsync(ActivityInfo activity, IEnumerable<IRegistration> registrations);

    /// <summary>Rezervasyon ücreti yoksa null.</summary>
    PaymentInfoDto? Describe(ActivityInfo activity, IRegistration registration, PaymentSettingsDto settings);

    /// <summary>Sitede kayıttan hemen sonra gösterilecek ödeme bilgisi (onaylı ve ödeme bekliyorsa; değilse null).</summary>
    Task<PaymentInfoDto?> FindPendingAsync(RegistrationTarget target, int activityId, string email);
}

public class PaymentService : IPaymentService
{
    private const int DefaultHours = 48;

    private readonly IPaymentRepository _repository;
    private readonly ISiteContentService _siteContent;

    public PaymentService(IPaymentRepository repository, ISiteContentService siteContent)
    {
        _repository = repository;
        _siteContent = siteContent;
    }

    public async Task<PaymentSettingsDto> GetSettingsAsync()
    {
        var texts = await _siteContent.GetTextsAsync();
        var hours = int.TryParse(texts["payment.hours"].Trim(), NumberStyles.Integer, CultureInfo.InvariantCulture, out var h) && h is >= 1 and <= 720
            ? h
            : DefaultHours;

        return new PaymentSettingsDto(texts["payment.iban"].Trim(), texts["payment.recipient"].Trim(), hours);
    }

    public async Task StartAsync(ActivityInfo activity, IEnumerable<IRegistration> registrations)
    {
        var pending = registrations
            .Where(r => RegistrationPayments.IsAwaiting(r) && r.PaymentDueAt is null)
            .ToList();

        if (pending.Count == 0)
        {
            return;
        }

        var settings = await GetSettingsAsync();
        var now = DateTime.Now;
        var due = now.AddHours(settings.Hours);

        // Buluşmadan en geç 2 saat önce ödenmiş olsun; son dakika kayıtlarına en az 1 saat tanınır.
        if (activity.StartsAt is DateTime start && start.AddHours(-2) < due)
        {
            due = start.AddHours(-2);
        }

        if (due < now.AddHours(1))
        {
            due = now.AddHours(1);
        }

        foreach (var registration in pending)
        {
            registration.PaymentDueAt = due;
        }

        await _repository.SaveAsync();
    }

    public async Task<PaymentInfoDto?> FindPendingAsync(RegistrationTarget target, int activityId, string email)
    {
        var registration = await _repository.FindActiveAsync(target == RegistrationTarget.Event, activityId, email);

        if (registration is null || !RegistrationPayments.IsAwaiting(registration) || registration.PaymentDueAt is null)
        {
            return null;
        }

        var activity = new ActivityInfo(target, activityId, "", "", null, null);
        return Describe(activity, registration, await GetSettingsAsync());
    }

    public PaymentInfoDto? Describe(ActivityInfo activity, IRegistration registration, PaymentSettingsDto settings)
    {
        if (registration.DepositAmount is not decimal amount || amount <= 0)
        {
            return null;
        }

        return new PaymentInfoDto
        {
            Amount = amount,
            DueAt = registration.PaymentDueAt,
            PaidAt = registration.PaidAt,
            Reference = RegistrationPayments.Reference(activity.Target == RegistrationTarget.Event, activity.Id, registration.Id),
            Iban = settings.Iban,
            Recipient = settings.Recipient
        };
    }
}
