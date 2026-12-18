using System.Security.Cryptography;
using KirmiziFil.Business.Localization;
using KirmiziFil.Business.Notifications;
using KirmiziFil.Business.Services;
using KirmiziFil.DataAccess.Repositories;
using KirmiziFil.Dto;
using KirmiziFil.Entities;
using Microsoft.Extensions.Caching.Memory;

namespace KirmiziFil.Business.Visitors;

/// <summary>"Kayıtlarım": ziyaretçi e-postasıyla kayıtlarını görür ve iptal eder.</summary>
public interface IVisitorService
{
    Task<VisitorRegistrationsDto> GetRegistrationsAsync(string email);

    Task<OperationResultDto> CancelAsync(string email, RegistrationTarget target, int registrationId);

    /// <summary>
    /// Bu adresle kayıt varsa 6 haneli kod gönderir. Kayıt olup olmadığı dışarıya söylenmez;
    /// yalnızca çok sık istekte hata döner.
    /// </summary>
    Task<OperationResultDto> SendCodeAsync(string email);

    bool VerifyCode(string email, string code);
}

public class VisitorService : IVisitorService
{
    private static readonly TimeSpan CodeLifetime = TimeSpan.FromMinutes(15);
    private static readonly TimeSpan ResendDelay = TimeSpan.FromMinutes(1);
    private const int MaxAttempts = 5;

    private sealed class CodeEntry
    {
        public string Code { get; init; } = "";
        public int Attempts { get; set; }
    }

    private readonly IVisitorRepository _visitors;
    private readonly IRegistrationAdminService _registrations;
    private readonly INotificationService _notifications;
    private readonly IMemoryCache _cache;
    private readonly IPaymentService _payments;

    public VisitorService(IVisitorRepository visitors, IRegistrationAdminService registrations, INotificationService notifications, IMemoryCache cache,
        IPaymentService payments)
    {
        _visitors = visitors;
        _registrations = registrations;
        _notifications = notifications;
        _cache = cache;
        _payments = payments;
    }

    public async Task<VisitorRegistrationsDto> GetRegistrationsAsync(string email)
    {
        email = VisitorTokenService.Normalize(email);
        var now = DateTime.Now;
        var items = new List<VisitorRegistrationDto>();
        PaymentSettingsDto? settings = null;

        foreach (var r in await _visitors.GetWorkshopRegistrationsAsync(email))
        {
            var w = r.Workshop!;
            var sessions = w.Sessions.OrderBy(s => s.StartDate).ToList();

            items.Add(new VisitorRegistrationDto
            {
                Target = RegistrationTarget.Workshop,
                RegistrationId = r.Id,
                ActivityId = w.Id,
                IsCourse = w.Kind == WorkshopKind.Course,
                Title = ContentLang.Pick(w.Title, w.TitleEn),
                PublicPath = ActivityKinds.PublicPath(w.Kind, w.Slug),
                Location = ContentLang.PickOptional(w.Location, w.LocationEn),
                StartsAt = sessions.FirstOrDefault()?.StartDate,
                EndsAt = sessions.LastOrDefault()?.EndDate,
                NextSessionAt = sessions.FirstOrDefault(s => s.StartDate > now)?.StartDate,
                SessionCount = sessions.Count,
                Status = r.Status,
                ActivityCancelled = w.CancelledAt is not null,
                RegisteredAt = r.CreatedAt,
                Payment = r.Status == RegistrationStatus.Confirmed
                    ? _payments.Describe(new ActivityInfo(RegistrationTarget.Workshop, w.Id, "", "", null, null), r, settings ??= await _payments.GetSettingsAsync())
                    : null
            });
        }

        foreach (var r in await _visitors.GetEventRegistrationsAsync(email))
        {
            var e = r.Event!;

            items.Add(new VisitorRegistrationDto
            {
                Target = RegistrationTarget.Event,
                RegistrationId = r.Id,
                ActivityId = e.Id,
                Title = ContentLang.Pick(e.Title, e.TitleEn),
                PublicPath = "/etkinlikler/" + e.Slug,
                Location = ContentLang.PickOptional(e.Location, e.LocationEn),
                StartsAt = e.StartDate,
                EndsAt = e.EndDate ?? e.StartDate,
                SessionCount = 1,
                Status = r.Status,
                ActivityCancelled = e.CancelledAt is not null,
                RegisteredAt = r.CreatedAt,
                Payment = r.Status == RegistrationStatus.Confirmed
                    ? _payments.Describe(new ActivityInfo(RegistrationTarget.Event, e.Id, "", "", null, null), r, settings ??= await _payments.GetSettingsAsync())
                    : null
            });
        }

        return new VisitorRegistrationsDto
        {
            Email = email,
            Upcoming = items.Where(i => !i.IsPast).OrderBy(i => i.NextSessionAt ?? i.StartsAt).ToList(),
            Past = items.Where(i => i.IsPast).OrderByDescending(i => i.StartsAt).Take(20).ToList()
        };
    }

    public async Task<OperationResultDto> CancelAsync(string email, RegistrationTarget target, int registrationId)
    {
        var list = await GetRegistrationsAsync(email);
        var item = list.Upcoming.FirstOrDefault(i => i.Target == target && i.RegistrationId == registrationId);

        if (item is null)
        {
            return OperationResultDto.Fail("Kayıt bulunamadı.");
        }

        if (!item.CanCancel)
        {
            return OperationResultDto.Fail(item.Status == RegistrationStatus.Cancelled
                ? "Bu kayıt zaten iptal edilmiş."
                : $"Bu {item.Noun} başladığı için kayıt buradan iptal edilemiyor.");
        }

        var result = await _registrations.CancelAsync(target, item.ActivityId, registrationId, byVisitor: true);

        return result.Succeeded
            ? OperationResultDto.Ok($"{item.Title} kaydın iptal edildi. Haber verdiğin için teşekkürler!")
            : result;
    }

    public async Task<OperationResultDto> SendCodeAsync(string email)
    {
        email = VisitorTokenService.Normalize(email);

        if (_cache.TryGetValue(SentKey(email), out _))
        {
            return OperationResultDto.Fail("Kod az önce gönderildi. Bir dakika sonra yeniden isteyebilirsin.");
        }

        _cache.Set(SentKey(email), true, ResendDelay);

        var list = await GetRegistrationsAsync(email);

        if (list.Upcoming.Count == 0 && list.Past.Count == 0)
        {
            return OperationResultDto.Ok(); // kayıt yok: kod göndermeyiz ama bunu söylemeyiz
        }

        var code = RandomNumberGenerator.GetInt32(0, 1_000_000).ToString("D6");
        _cache.Set(CodeKey(email), new CodeEntry { Code = code }, CodeLifetime);

        await _notifications.VisitorCodeAsync(email, code);
        return OperationResultDto.Ok();
    }

    public bool VerifyCode(string email, string code)
    {
        email = VisitorTokenService.Normalize(email);

        if (!_cache.TryGetValue(CodeKey(email), out CodeEntry? entry) || entry is null)
        {
            return false;
        }

        if (++entry.Attempts > MaxAttempts)
        {
            _cache.Remove(CodeKey(email));
            return false;
        }

        var ok = CryptographicOperations.FixedTimeEquals(
            System.Text.Encoding.ASCII.GetBytes(entry.Code),
            System.Text.Encoding.ASCII.GetBytes((code ?? "").Trim()));

        if (ok)
        {
            _cache.Remove(CodeKey(email));
        }

        return ok;
    }

    private static string CodeKey(string email) => "visitor-code:" + email;

    private static string SentKey(string email) => "visitor-code-sent:" + email;
}
