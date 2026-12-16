using System.Net.Mail;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using KirmiziFil.Business.Notifications;
using KirmiziFil.DataAccess.Repositories;
using KirmiziFil.Dto;
using KirmiziFil.Entities;

namespace KirmiziFil.Business.Services;

/// <summary>
/// Düzenleyen erişimi: editör ya da yönetici olmayan düzenleyene kişiye özel, süreli, kapatılabilir gizli bağlantı.
/// Düzenleyen taahhüdü kabul ettikten sonra kayıt listesini görür, katılımcılara e-posta gönderir ve yoklama alır.
/// </summary>
public interface IOrganizerAccessService
{
    Task<List<OrganizerAccessDto>> GetForAsync(RegistrationTarget target, int id);

    /// <summary>Yeni erişim oluşturur ve bağlantıyı düzenleyene e-postayla gönderir. siteRoot: "https://alanadi".</summary>
    Task<OrganizerLinkResultDto> CreateAsync(RegistrationTarget target, int id, OrganizerAccessCreateDto dto, string siteRoot, int? userId);

    /// <summary>Yeni bağlantı üretir (eskisi çalışmaz), kapalıysa yeniden açar ve e-postayla gönderir.</summary>
    Task<OrganizerLinkResultDto> RenewAsync(RegistrationTarget target, int id, int accessId, DateTime? expiresAt, string siteRoot);

    Task<OperationResultDto> RevokeAsync(RegistrationTarget target, int id, int accessId);

    /// <summary>Düzenleyen sayfası. Taahhüt kabul edilmediyse kişi listesi boş döner.</summary>
    Task<(OrganizerOpenStatus Status, OrganizerSessionDto? Session)> OpenAsync(string token);

    Task<OperationResultDto> AcceptCommitmentAsync(string token);

    /// <summary>Atölye ve etkinliklerde tek yoklama (yalnızca onaylı kayıtlar).</summary>
    Task<OperationResultDto> SetAttendanceAsync(string token, int registrationId, bool? attended);

    /// <summary>Kurslarda ders ders yoklama.</summary>
    Task<OperationResultDto> SetLessonAttendanceAsync(string token, int registrationId, int sessionId, bool? attended);

    Task<OperationResultDto> SendMessageAsync(string token, OrganizerMessageDto dto);
}

public partial class OrganizerAccessService : IOrganizerAccessService
{
    /// <summary>Bir düzenleyen 24 saatte en fazla bu kadar gönderim yapabilir (her gönderim birden çok kişiye gidebilir).</summary>
    public const int DailyMessageLimit = 10;

    private const int DefaultDaysAfter = 7;

    private readonly IOrganizerAccessRepository _repository;
    private readonly IRegistrationAdminService _registrations;
    private readonly ICourseAttendanceService _attendance;
    private readonly INotificationService _notifications;

    public OrganizerAccessService(
        IOrganizerAccessRepository repository,
        IRegistrationAdminService registrations,
        ICourseAttendanceService attendance,
        INotificationService notifications)
    {
        _repository = repository;
        _registrations = registrations;
        _attendance = attendance;
        _notifications = notifications;
    }

    public async Task<List<OrganizerAccessDto>> GetForAsync(RegistrationTarget target, int id)
    {
        var accesses = await _repository.GetForAsync((OrganizerTarget)target, id);
        var counts = await _repository.CountMessagesAsync(accesses.Select(a => a.Id));

        return accesses.Select(a => new OrganizerAccessDto
        {
            Id = a.Id,
            FullName = a.FullName,
            Email = a.Email,
            Phone = a.Phone,
            CreatedAt = a.CreatedAt,
            LinkCreatedAt = a.LinkCreatedAt,
            ExpiresAt = a.ExpiresAt,
            RevokedAt = a.RevokedAt,
            CommitmentAcceptedAt = a.CommitmentAcceptedAt,
            LastUsedAt = a.LastUsedAt,
            MessageCount = counts.GetValueOrDefault(a.Id)
        }).ToList();
    }

    public async Task<OrganizerLinkResultDto> CreateAsync(RegistrationTarget target, int id, OrganizerAccessCreateDto dto, string siteRoot, int? userId)
    {
        var list = await _registrations.GetListAsync(target, id);

        if (list is null)
        {
            return OrganizerLinkResultDto.Fail("Buluşma bulunamadı.");
        }

        var name = (dto.FullName ?? "").Trim();
        var email = (dto.Email ?? "").Trim();

        if (name.Length == 0 || name.Length > 100)
        {
            return OrganizerLinkResultDto.Fail("Düzenleyenin adını yaz (en fazla 100 karakter).");
        }

        if (!IsEmail(email))
        {
            return OrganizerLinkResultDto.Fail("Düzenleyenin geçerli bir e-posta adresini yaz; bağlantı ve katılımcı yanıtları buraya gelir.");
        }

        var expiresAt = await ExpiryAsync(list, dto.ExpiresAt);

        if (expiresAt is null)
        {
            return OrganizerLinkResultDto.Fail("Son geçerlilik tarihi bugünden sonra ve en fazla bir yıl içinde olmalı.");
        }

        var existing = (await _repository.GetForAsync((OrganizerTarget)target, id))
            .FirstOrDefault(a => a.RevokedAt is null && a.ExpiresAt > DateTime.Now
                && string.Equals(a.Email, email, StringComparison.OrdinalIgnoreCase));

        if (existing is not null)
        {
            return OrganizerLinkResultDto.Fail($"{email} için açık bir erişim zaten var. Bağlantıyı kaybettiyse listeden “Yeni bağlantı” de.");
        }

        var token = NewToken();
        var access = new OrganizerAccess
        {
            Target = (OrganizerTarget)target,
            TargetId = id,
            FullName = name,
            Email = email,
            Phone = string.IsNullOrWhiteSpace(dto.Phone) ? null : dto.Phone.Trim(),
            TokenHash = Hash(token),
            LinkCreatedAt = DateTime.Now,
            ExpiresAt = expiresAt.Value,
            CreatedByUserId = userId
        };

        _repository.Add(access);
        await _repository.SaveAsync();

        return await SendLinkAsync(list, access, token, siteRoot);
    }

    public async Task<OrganizerLinkResultDto> RenewAsync(RegistrationTarget target, int id, int accessId, DateTime? expiresAt, string siteRoot)
    {
        var access = await _repository.GetAsync(accessId);
        var list = await _registrations.GetListAsync(target, id);

        if (access is null || list is null || access.Target != (OrganizerTarget)target || access.TargetId != id)
        {
            return OrganizerLinkResultDto.Fail("Erişim bulunamadı.");
        }

        DateTime? expiry = access.ExpiresAt;

        if (expiresAt is not null || access.ExpiresAt < DateTime.Now.AddDays(1))
        {
            expiry = await ExpiryAsync(list, expiresAt);

            if (expiry is null)
            {
                return OrganizerLinkResultDto.Fail("Son geçerlilik tarihi bugünden sonra ve en fazla bir yıl içinde olmalı.");
            }
        }

        var token = NewToken();
        access.TokenHash = Hash(token);
        access.LinkCreatedAt = DateTime.Now;
        access.ExpiresAt = expiry.Value;
        access.RevokedAt = null;
        await _repository.SaveAsync();

        return await SendLinkAsync(list, access, token, siteRoot);
    }

    public async Task<OperationResultDto> RevokeAsync(RegistrationTarget target, int id, int accessId)
    {
        var access = await _repository.GetAsync(accessId);

        if (access is null || access.Target != (OrganizerTarget)target || access.TargetId != id)
        {
            return OperationResultDto.Fail("Erişim bulunamadı.");
        }

        access.RevokedAt ??= DateTime.Now;
        await _repository.SaveAsync();
        return OperationResultDto.Ok($"{access.FullName} için erişim kapatıldı; bağlantı artık çalışmaz.");
    }

    public async Task<(OrganizerOpenStatus Status, OrganizerSessionDto? Session)> OpenAsync(string token)
    {
        var (status, access) = await FindAsync(token);

        if (access is null)
        {
            return (status, null);
        }

        var target = (RegistrationTarget)access.Target;
        var list = await _registrations.GetListAsync(target, access.TargetId);

        if (list is null)
        {
            return (OrganizerOpenStatus.NotFound, null);
        }

        if (access.LastUsedAt is null || access.LastUsedAt < DateTime.Now.AddMinutes(-5))
        {
            access.LastUsedAt = DateTime.Now;
            await _repository.SaveAsync();
        }

        var accepted = access.CommitmentAcceptedAt is not null;

        // İptal edilen kayıtlar düzenleyene gösterilmez
        list.Items = accepted
            ? list.Items.Where(i => i.Status != RegistrationStatus.Cancelled).ToList()
            : new List<RegistrationItemDto>();

        var course = accepted && list.IsCourse ? await _attendance.GetAsync(access.TargetId) : null;
        var sent = await _repository.CountMessagesSinceAsync(access.Id, DateTime.Now.AddDays(-1));

        return (OrganizerOpenStatus.Ok, new OrganizerSessionDto
        {
            AccessId = access.Id,
            OrganizerName = access.FullName,
            OrganizerEmail = access.Email,
            ExpiresAt = access.ExpiresAt,
            CommitmentAcceptedAt = access.CommitmentAcceptedAt,
            List = list,
            Course = course,
            MessagesLeft = Math.Max(0, DailyMessageLimit - sent)
        });
    }

    public async Task<OperationResultDto> AcceptCommitmentAsync(string token)
    {
        var (_, access) = await FindAsync(token);

        if (access is null)
        {
            return OperationResultDto.Fail("Bağlantı geçersiz ya da süresi dolmuş.");
        }

        access.CommitmentAcceptedAt ??= DateTime.Now;
        access.LastUsedAt = DateTime.Now;
        await _repository.SaveAsync();
        return OperationResultDto.Ok();
    }

    public async Task<OperationResultDto> SetAttendanceAsync(string token, int registrationId, bool? attended)
    {
        var (access, list, error) = await AuthorizeAsync(token);

        if (error is not null)
        {
            return error;
        }

        if (list!.Items.All(i => i.Id != registrationId || i.Status != RegistrationStatus.Confirmed))
        {
            return OperationResultDto.Fail("Yoklama yalnızca onaylı kayıtlar için alınır.");
        }

        return await _registrations.SetAttendanceAsync((RegistrationTarget)access!.Target, access.TargetId, registrationId, attended);
    }

    public async Task<OperationResultDto> SetLessonAttendanceAsync(string token, int registrationId, int sessionId, bool? attended)
    {
        var (access, list, error) = await AuthorizeAsync(token);

        if (error is not null)
        {
            return error;
        }

        if (!list!.IsCourse)
        {
            return OperationResultDto.Fail("Ders ders yoklama yalnızca kurslarda var.");
        }

        return await _attendance.SetAsync(access!.TargetId, registrationId, sessionId, attended);
    }

    public async Task<OperationResultDto> SendMessageAsync(string token, OrganizerMessageDto dto)
    {
        var (access, list, error) = await AuthorizeAsync(token);

        if (error is not null)
        {
            return error;
        }

        var subject = (dto.Subject ?? "").Trim();
        var message = (dto.Message ?? "").Trim();

        if (subject.Length < 3 || subject.Length > 100)
        {
            return OperationResultDto.Fail("Konu 3–100 karakter olmalı.");
        }

        if (message.Length < 10 || message.Length > 3000)
        {
            return OperationResultDto.Fail("Mesaj 10–3000 karakter olmalı.");
        }

        var sentToday = await _repository.CountMessagesSinceAsync(access!.Id, DateTime.Now.AddDays(-1));

        if (sentToday >= DailyMessageLimit)
        {
            return OperationResultDto.Fail($"24 saatte en fazla {DailyMessageLimit} gönderim yapılabilir. Acil bir durumsa telefon ya da WhatsApp kullan.");
        }

        var people = list!.Items.Where(i => i.Status is RegistrationStatus.Confirmed or RegistrationStatus.Waitlisted);

        var recipients = (dto.Recipients ?? "") switch
        {
            "onayli" => people.Where(i => i.Status == RegistrationStatus.Confirmed),
            "bekleme" => people.Where(i => i.Status == RegistrationStatus.Waitlisted),
            "hepsi" => people,
            var single when int.TryParse(single, out var regId) => people.Where(i => i.Id == regId),
            _ => Enumerable.Empty<RegistrationItemDto>()
        };

        var withEmail = recipients.Where(i => !string.IsNullOrWhiteSpace(i.Email)).ToList();

        if (withEmail.Count == 0)
        {
            return OperationResultDto.Fail("Seçtiğin kişilerin e-posta adresi yok. Telefonla ya da WhatsApp'tan ulaşabilirsin.");
        }

        var activity = ActivityInfo.From(list);
        var sent = 0;

        foreach (var person in withEmail)
        {
            var english = person.Language == RegistrationLanguages.English;

            if (await _notifications.OrganizerMessageAsync(activity, person.Email!, person.FullName, access.FullName, access.Email, subject, message, english))
            {
                sent++;
            }
        }

        _repository.AddMessage(new OrganizerMessage { OrganizerAccessId = access.Id, Subject = subject, RecipientCount = sent });
        await _repository.SaveAsync();

        var withoutEmail = recipients.Count() - withEmail.Count;
        var note = withoutEmail > 0 ? $" {withoutEmail} kişinin e-postası yok; onlara telefonla ulaş." : "";

        return sent == 0
            ? OperationResultDto.Fail("E-posta gönderilemedi. Biraz sonra yeniden dene ya da Kırmızı Fil ekibine haber ver.")
            : OperationResultDto.Ok($"Mesaj {sent} kişiye gönderildi.{note}");
    }

    // ---- Yardımcılar

    private async Task<(OrganizerAccess? Access, RegistrationListDto? List, OperationResultDto? Error)> AuthorizeAsync(string token)
    {
        var (_, access) = await FindAsync(token);

        if (access is null)
        {
            return (null, null, OperationResultDto.Fail("Bağlantı geçersiz ya da süresi dolmuş."));
        }

        if (access.CommitmentAcceptedAt is null)
        {
            return (null, null, OperationResultDto.Fail("Önce gizlilik taahhüdünü kabul etmelisin."));
        }

        var list = await _registrations.GetListAsync((RegistrationTarget)access.Target, access.TargetId);

        return list is null
            ? (null, null, OperationResultDto.Fail("Buluşma bulunamadı."))
            : (access, list, null);
    }

    private async Task<(OrganizerOpenStatus Status, OrganizerAccess? Access)> FindAsync(string? token)
    {
        if (string.IsNullOrEmpty(token) || !TokenPattern().IsMatch(token))
        {
            return (OrganizerOpenStatus.NotFound, null);
        }

        var access = await _repository.GetByTokenHashAsync(Hash(token));

        if (access is null)
        {
            return (OrganizerOpenStatus.NotFound, null);
        }

        if (access.RevokedAt is not null)
        {
            return (OrganizerOpenStatus.Revoked, null);
        }

        if (access.ExpiresAt < DateTime.Now)
        {
            return (OrganizerOpenStatus.Expired, null);
        }

        return (OrganizerOpenStatus.Ok, access);
    }

    private async Task<OrganizerLinkResultDto> SendLinkAsync(RegistrationListDto list, OrganizerAccess access, string token, string siteRoot)
    {
        var url = siteRoot.TrimEnd('/') + "/duzenleyen/" + token;
        var emailed = await _notifications.OrganizerInviteAsync(ActivityInfo.From(list), access.Email, access.FullName, url, access.ExpiresAt);

        return new OrganizerLinkResultDto
        {
            Succeeded = true,
            Url = url,
            FullName = access.FullName,
            Phone = access.Phone,
            Email = access.Email,
            Emailed = emailed,
            ExpiresAt = access.ExpiresAt
        };
    }

    /// <summary>
    /// Verilen tarih (gün sonuna yuvarlanır) ya da varsayılan: son buluşmadan 7 gün sonrası.
    /// Geçmişte ya da bir yıldan uzaksa null.
    /// </summary>
    private async Task<DateTime?> ExpiryAsync(RegistrationListDto list, DateTime? requested)
    {
        if (requested is DateTime date)
        {
            var end = date.Date.AddDays(1).AddSeconds(-1);
            return end > DateTime.Now && end <= DateTime.Now.AddYears(1) ? end : null;
        }

        var last = list.StartsAt ?? DateTime.Now;

        if (list.IsCourse && await _attendance.GetAsync(list.TargetId) is { Lessons.Count: > 0 } course)
        {
            last = course.Lessons.Max(l => l.EndDate);
        }

        var expiry = last.Date.AddDays(DefaultDaysAfter + 1).AddSeconds(-1);
        var minimum = DateTime.Now.Date.AddDays(DefaultDaysAfter + 1).AddSeconds(-1);
        return expiry < minimum ? minimum : expiry;
    }

    private static bool IsEmail(string value) =>
        value.Length is > 3 and <= 150 && MailAddress.TryCreate(value, out var address) && address.Address == value;

    private static string NewToken() =>
        Convert.ToBase64String(RandomNumberGenerator.GetBytes(24)).TrimEnd('=').Replace('+', '-').Replace('/', '_');

    private static string Hash(string token) =>
        Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(token))).ToLowerInvariant();

    [GeneratedRegex("^[A-Za-z0-9_-]{20,64}$")]
    private static partial Regex TokenPattern();
}
