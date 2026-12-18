using System.Globalization;
using KirmiziFil.Business.Content;
using KirmiziFil.Business.Notifications;
using KirmiziFil.DataAccess.Repositories;
using KirmiziFil.Dto;
using KirmiziFil.Entities;
using Microsoft.EntityFrameworkCore;

namespace KirmiziFil.Business.Services;

public class RegistrationAdminService : IRegistrationAdminService
{
    private static readonly CultureInfo Turkish = new("tr-TR");

    private readonly IWorkshopRepository _workshops;
    private readonly IEventRepository _events;
    private readonly INotificationService _notifications;
    private readonly INotificationCenter _center;
    private readonly IPaymentService _payments;

    public RegistrationAdminService(IWorkshopRepository workshops, IEventRepository events, INotificationService notifications,
        INotificationCenter center, IPaymentService payments)
    {
        _workshops = workshops;
        _events = events;
        _notifications = notifications;
        _center = center;
        _payments = payments;
    }

    public async Task<RegistrationListDto?> GetListAsync(RegistrationTarget target, int id)
    {
        var info = await GetInfoAsync(target, id);

        if (info is null)
        {
            return null;
        }

        var registrations = await GetRegistrationsAsync(target, id);
        var queue = 0;

        info.Items = registrations.Select(r => new RegistrationItemDto
        {
            Id = r.Id,
            FullName = r.FullName,
            Email = r.Email,
            Phone = r.Phone,
            Note = r.Note,
            Status = r.Status,
            CreatedAt = r.CreatedAt,
            Source = r.Source,
            Attended = r.Attended,
            StatusChangedAt = r.StatusChangedAt,
            Language = r.Language,
            CancelledBy = r.CancelledBy,
            DepositAmount = r.DepositAmount,
            PaymentDueAt = r.PaymentDueAt,
            PaidAt = r.PaidAt,
            PaymentReference = r.DepositAmount > 0 ? RegistrationPayments.Reference(target == RegistrationTarget.Event, id, r.Id) : null,
            QueuePosition = r.Status == RegistrationStatus.Waitlisted ? ++queue : null
        }).ToList();

        info.NeedsDecision = info.MinParticipants is not null
            && info.CancelledAt is null
            && info.GoAheadAt is null
            && info.StartsAt > DateTime.Now
            && DateTime.Now >= info.DecisionAt
            && info.ConfirmedCount < info.MinParticipants;

        return info;
    }

    public async Task<OperationResultDto> AddAsync(RegistrationTarget target, int id, ManualRegistrationDto dto)
    {
        var info = await GetInfoAsync(target, id);

        if (info is null)
        {
            return OperationResultDto.Fail("Kayıt bulunamadı.");
        }

        if (!info.AcceptsRegistrations)
        {
            return OperationResultDto.Fail("Bu etkinlikte kayıt alınmıyor (“Kayıt gerekmez” seçili).");
        }

        if (info.IsCancelled)
        {
            return OperationResultDto.Fail($"Bu {ActivityKinds.Noun(target, info.IsCourse)} iptal edildi; kayıt eklenemez.");
        }

        var email = string.IsNullOrWhiteSpace(dto.Email) ? null : dto.Email.Trim().ToLowerInvariant();
        var phone = string.IsNullOrWhiteSpace(dto.Phone) ? null : dto.Phone.Trim();

        if (email is null && phone is null)
        {
            return OperationResultDto.Fail("E-posta ya da telefondan en az birini yaz; gerekince ulaşabilmek için.");
        }

        if (email is not null && await HasActiveAsync(target, id, email))
        {
            return OperationResultDto.Fail("Bu e-posta adresiyle zaten bir kayıt var.");
        }

        var now = DateTime.Now;

        void Fill(IRegistration r)
        {
            r.FullName = dto.FullName.Trim();
            r.Email = email;
            r.Phone = phone;
            r.Note = string.IsNullOrWhiteSpace(dto.Note) ? null : dto.Note.Trim();
            r.Source = RegistrationSources.Panel;
            r.ConsentGivenAt = now;
            r.DepositAmount = info.DepositAmount > 0 ? info.DepositAmount : null;
        }

        try
        {
            RegistrationStatus status;
            IRegistration added;

            if (target == RegistrationTarget.Workshop)
            {
                var r = new WorkshopRegistration { WorkshopId = id };
                added = r;
                Fill(r);

                if (dto.OverCapacity && !info.HasFreeSpot)
                {
                    r.Status = RegistrationStatus.Confirmed;
                    await _workshops.AddRegistrationDirectAsync(r);
                    status = r.Status;
                }
                else
                {
                    status = await _workshops.AddRegistrationAsync(r, info.Capacity);
                }
            }
            else
            {
                var r = new EventRegistration { EventId = id };
                added = r;
                Fill(r);

                if (dto.OverCapacity && !info.HasFreeSpot)
                {
                    r.Status = RegistrationStatus.Confirmed;
                    await _events.AddRegistrationDirectAsync(r);
                    status = r.Status;
                }
                else
                {
                    status = await _events.AddRegistrationAsync(r, info.Capacity);
                }
            }

            await _payments.StartAsync(ActivityInfo.From(info), new[] { added });
            await _notifications.RegistrationCreatedAsync(ActivityInfo.From(info), added);

            return OperationResultDto.Ok(status == RegistrationStatus.Confirmed
                ? $"{dto.FullName.Trim()} eklendi (onaylı)."
                : $"Kontenjan dolu; {dto.FullName.Trim()} bekleme listesine eklendi.");
        }
        catch (DbUpdateException)
        {
            return OperationResultDto.Fail("Bu e-posta adresiyle zaten bir kayıt var.");
        }
    }

    public async Task<OperationResultDto> CancelAsync(RegistrationTarget target, int id, int registrationId, bool byVisitor = false)
    {
        var info = await GetInfoAsync(target, id);
        var registration = await GetRegistrationAsync(target, id, registrationId);

        if (info is null || registration is null)
        {
            return OperationResultDto.Fail("Kayıt bulunamadı.");
        }

        if (registration.Status == RegistrationStatus.Cancelled)
        {
            return OperationResultDto.Ok("Kayıt zaten iptal edilmiş.");
        }

        var wasConfirmed = registration.Status == RegistrationStatus.Confirmed;

        registration.Status = RegistrationStatus.Cancelled;
        registration.StatusChangedAt = DateTime.Now;
        registration.CancelledBy = byVisitor ? RegistrationCancellers.Visitor : RegistrationCancellers.Panel;
        await SaveAsync(target);

        var message = $"{registration.FullName} kaydı iptal edildi.";
        var activity = ActivityInfo.From(info);
        var promotedCount = 0;

        if (wasConfirmed)
        {
            var promoted = await PromoteAsync(target, id, info.Capacity);
            promotedCount = promoted.Count;

            if (promoted.Count > 0)
            {
                await _payments.StartAsync(activity, promoted);
                await _notifications.PromotedAsync(activity, promoted);
                message += $" Bekleme listesinden alındı: {string.Join(", ", promoted.Select(p => p.FullName))}.";
            }
        }

        // Etkinlik geçmişse kişiye haber vermeye gerek yok (yoklama düzeltmesi vb.)
        if (info.StartsAt is null || info.StartsAt > DateTime.Now)
        {
            await _notifications.RegistrationCancelledAsync(activity, registration, byVisitor);

            if (!string.IsNullOrWhiteSpace(registration.Email) && !byVisitor)
            {
                message += " Kişiye e-postayla bildirildi.";
            }
        }

        if (byVisitor)
        {
            await _center.NotifyAsync(NotificationRequests.RegistrationCancelledByVisitor(activity, registration, promotedCount));
        }

        return OperationResultDto.Ok(message);
    }

    public async Task<OperationResultDto> RestoreAsync(RegistrationTarget target, int id, int registrationId)
    {
        var info = await GetInfoAsync(target, id);
        var registration = await GetRegistrationAsync(target, id, registrationId);

        if (info is null || registration is null)
        {
            return OperationResultDto.Fail("Kayıt bulunamadı.");
        }

        if (registration.Status != RegistrationStatus.Cancelled)
        {
            return OperationResultDto.Ok("Kayıt zaten aktif.");
        }

        if (registration.Email is not null && await HasActiveAsync(target, id, registration.Email))
        {
            return OperationResultDto.Fail("Bu e-posta adresiyle aktif başka bir kayıt var.");
        }

        // Geri alınan kayıt bekleme listesinin sonuna girer; yer varsa hemen onaylanır.
        registration.Status = info.HasFreeSpot ? RegistrationStatus.Confirmed : RegistrationStatus.Waitlisted;
        registration.StatusChangedAt = DateTime.Now;
        registration.CancelledBy = null;
        registration.CreatedAt = registration.Status == RegistrationStatus.Waitlisted ? DateTime.Now : registration.CreatedAt;

        // Ödenmemiş rezervasyon geri alınınca ödeme süresi yeniden başlar
        if (registration.PaidAt is null)
        {
            registration.PaymentDueAt = null;
        }

        try
        {
            await SaveAsync(target);
        }
        catch (DbUpdateException)
        {
            return OperationResultDto.Fail("Bu e-posta adresiyle aktif başka bir kayıt var.");
        }

        await _payments.StartAsync(ActivityInfo.From(info), new[] { registration });

        return OperationResultDto.Ok(registration.Status == RegistrationStatus.Confirmed
            ? $"{registration.FullName} kaydı geri alındı (onaylı)."
            : $"Kontenjan dolu; {registration.FullName} bekleme listesine alındı.");
    }

    public async Task<OperationResultDto> ConfirmAsync(RegistrationTarget target, int id, int registrationId, bool overCapacity)
    {
        var info = await GetInfoAsync(target, id);
        var registration = await GetRegistrationAsync(target, id, registrationId);

        if (info is null || registration is null)
        {
            return OperationResultDto.Fail("Kayıt bulunamadı.");
        }

        if (registration.Status != RegistrationStatus.Waitlisted)
        {
            return OperationResultDto.Ok("Kayıt zaten bekleme listesinde değil.");
        }

        if (!info.HasFreeSpot && !overCapacity)
        {
            return OperationResultDto.Fail("Kontenjan dolu. Yine de onaylamak için “Kontenjanı aşarak onayla”yı kullan ya da kontenjanı artır.");
        }

        registration.Status = RegistrationStatus.Confirmed;
        registration.StatusChangedAt = DateTime.Now;
        await SaveAsync(target);

        await _payments.StartAsync(ActivityInfo.From(info), new[] { registration });
        await _notifications.PromotedAsync(ActivityInfo.From(info), new[] { registration });

        return OperationResultDto.Ok($"{registration.FullName} onaylandı.");
    }

    public async Task<OperationResultDto> SetAttendanceAsync(RegistrationTarget target, int id, int registrationId, bool? attended)
    {
        var registration = await GetRegistrationAsync(target, id, registrationId);

        if (registration is null)
        {
            return OperationResultDto.Fail("Kayıt bulunamadı.");
        }

        registration.Attended = attended;
        await SaveAsync(target);
        return OperationResultDto.Ok();
    }

    public async Task<OperationResultDto> SetPaidAsync(RegistrationTarget target, int id, int registrationId, bool paid)
    {
        var info = await GetInfoAsync(target, id);
        var registration = await GetRegistrationAsync(target, id, registrationId);

        if (info is null || registration is null)
        {
            return OperationResultDto.Fail("Kayıt bulunamadı.");
        }

        if (!(registration.DepositAmount > 0))
        {
            return OperationResultDto.Fail("Bu kayıtta rezervasyon ücreti yok.");
        }

        var activity = ActivityInfo.From(info);

        if (paid)
        {
            if (registration.PaidAt is not null)
            {
                return OperationResultDto.Ok("Zaten ödendi olarak işaretli.");
            }

            if (registration.Status == RegistrationStatus.Cancelled)
            {
                return OperationResultDto.Fail("Kayıt iptal edilmiş. Önce “Geri al” ile kaydı geri al, sonra ödendi olarak işaretle.");
            }

            registration.PaidAt = DateTime.Now;
            await SaveAsync(target);

            if (registration.Status == RegistrationStatus.Confirmed)
            {
                await _notifications.PaymentConfirmedAsync(activity, registration);
            }

            return OperationResultDto.Ok(string.IsNullOrWhiteSpace(registration.Email)
                ? $"{registration.FullName}: ödendi olarak işaretlendi."
                : $"{registration.FullName}: ödendi olarak işaretlendi, kişiye onay e-postası gönderildi.");
        }

        if (registration.PaidAt is null)
        {
            return OperationResultDto.Ok("Zaten ödenmedi olarak görünüyor.");
        }

        // Yanlışlıkla "Ödendi" dendiyse: ödeme süresi yeniden başlar (e-posta gönderilmez)
        registration.PaidAt = null;
        registration.PaymentDueAt = null;
        await SaveAsync(target);
        await _payments.StartAsync(activity, new[] { registration });

        return OperationResultDto.Ok($"{registration.FullName}: ödeme işareti kaldırıldı; ödeme süresi yeniden başladı.");
    }

    public async Task<OperationResultDto> CancelForNonPaymentAsync(RegistrationTarget target, int id, int registrationId)
    {
        var info = await GetInfoAsync(target, id);
        var registration = await GetRegistrationAsync(target, id, registrationId);

        if (info is null || registration is null)
        {
            return OperationResultDto.Fail("Kayıt bulunamadı.");
        }

        // Bu arada ödendi denmiş ya da süre uzatılmış olabilir
        if (!RegistrationPayments.IsAwaiting(registration) || registration.PaymentDueAt is null || registration.PaymentDueAt > DateTime.Now)
        {
            return OperationResultDto.Fail("Ödeme bekleyen, süresi dolmuş bir kayıt değil.");
        }

        registration.Status = RegistrationStatus.Cancelled;
        registration.StatusChangedAt = DateTime.Now;
        registration.CancelledBy = RegistrationCancellers.Payment;
        await SaveAsync(target);

        var activity = ActivityInfo.From(info);
        await _notifications.PaymentExpiredAsync(activity, registration);

        var promoted = await PromoteAsync(target, id, info.Capacity);

        if (promoted.Count > 0)
        {
            await _payments.StartAsync(activity, promoted);
            await _notifications.PromotedAsync(activity, promoted);
        }

        await _center.NotifyAsync(NotificationRequests.RegistrationCancelledForPayment(activity, registration, promoted.Count));

        return OperationResultDto.Ok();
    }

    public async Task<OperationResultDto> CancelActivityAsync(RegistrationTarget target, int id, string message)
    {
        if (string.IsNullOrWhiteSpace(message))
        {
            return OperationResultDto.Fail("Katılımcılara gidecek mesajı yaz.");
        }

        if (message.Length > 2000)
        {
            return OperationResultDto.Fail("Mesaj en fazla 2000 karakter olabilir.");
        }

        var info = await GetInfoAsync(target, id);
        var activity = await GetActivityAsync(target, id);

        if (info is null || activity is null)
        {
            return OperationResultDto.Fail("Kayıt bulunamadı.");
        }

        if (activity.CancelledAt is not null)
        {
            return OperationResultDto.Ok("Zaten iptal edilmiş.");
        }

        activity.CancelledAt = DateTime.Now;
        activity.CancellationMessage = message.Trim();
        await SaveAsync(target);

        var recipients = (await GetRegistrationsAsync(target, id))
            .Where(r => r.Status != RegistrationStatus.Cancelled)
            .ToList();

        var sent = await _notifications.ActivityCancelledAsync(ActivityInfo.From(info), recipients, message.Trim());
        var withoutEmail = recipients.Count(r => string.IsNullOrWhiteSpace(r.Email));

        var result = $"İptal edildi. {sent} kişiye e-posta gönderildi.";

        if (withoutEmail > 0)
        {
            result += $" {withoutEmail} kişinin e-postası yok; onlara telefonla haber vermelisin.";
        }

        return OperationResultDto.Ok(result);
    }

    public async Task<OperationResultDto> UndoCancelActivityAsync(RegistrationTarget target, int id)
    {
        var activity = await GetActivityAsync(target, id);

        if (activity is null)
        {
            return OperationResultDto.Fail("Kayıt bulunamadı.");
        }

        activity.CancelledAt = null;
        activity.CancellationMessage = null;
        await SaveAsync(target);

        return OperationResultDto.Ok("İptal geri alındı; kayıt yeniden açık. Katılımcılara ayrıca haber vermeyi unutma.");
    }

    public async Task<OperationResultDto> GoAheadAsync(RegistrationTarget target, int id)
    {
        var activity = await GetActivityAsync(target, id);

        if (activity is null)
        {
            return OperationResultDto.Fail("Kayıt bulunamadı.");
        }

        activity.GoAheadAt = DateTime.Now;
        await SaveAsync(target);

        return OperationResultDto.Ok("Tamam, asgari sayıya ulaşılmasa da yapılacak. Uyarı kaldırıldı.");
    }

    public string DefaultCancellationMessage(RegistrationListDto list)
    {
        var noun = list.Target == RegistrationTarget.Event ? "etkinliği" : list.IsCourse ? "kursu" : "atölyesi";
        var when = list.StartsAt?.ToString("d MMMM dddd HH:mm", Turkish) ?? "";
        var reason = list.MinParticipants is not null && list.ConfirmedCount < list.MinParticipants
            ? "yeterli katılım sağlanamadığı için"
            : "beklenmedik bir durum nedeniyle";

        return $"Merhaba {{ad}},\n\n{when} tarihli {list.Title} {noun} {reason} iptal edildi. Bu durum için üzgünüz.\n\n"
             + "Ödeme yaptıysan iade için seninle ayrıca iletişime geçeceğiz. Yeni tarihleri sitemizden takip edebilirsin.\n\n"
             + "Sevgiyle,\nKırmızı Fil";
    }

    // ---------------- Atölye / etkinlik ayrımı ----------------

    private async Task<IActivity?> GetActivityAsync(RegistrationTarget target, int id)
    {
        return target == RegistrationTarget.Workshop
            ? await _workshops.GetByIdAsync(id)
            : await _events.GetByIdAsync(id);
    }

    private async Task<RegistrationListDto?> GetInfoAsync(RegistrationTarget target, int id)
    {
        if (target == RegistrationTarget.Workshop)
        {
            var w = await _workshops.GetByIdAsync(id);

            return w is null ? null : new RegistrationListDto
            {
                Target = target,
                TargetId = w.Id,
                Title = w.Title,
                IsCourse = w.Kind == WorkshopKind.Course,
                PublicPath = ActivityKinds.PublicPath(w.Kind, w.Slug),
                StartsAt = w.Sessions.Count > 0 ? w.Sessions.Min(s => s.StartDate) : null,
                SessionCount = w.Sessions.Count,
                Location = w.Location,
                Capacity = w.Capacity,
                DepositAmount = w.DepositAmount,
                IsPublished = w.IsPublished,
                MinParticipants = w.MinParticipants,
                DecisionAt = ActivityRules.DecisionAt(w, w.Sessions.Count > 0 ? w.Sessions.Min(s => s.StartDate) : null),
                GoAheadAt = w.GoAheadAt,
                CancelledAt = w.CancelledAt,
                CancellationMessage = w.CancellationMessage
            };
        }

        var e = await _events.GetByIdAsync(id);

        return e is null ? null : new RegistrationListDto
        {
            Target = target,
            TargetId = e.Id,
            Title = e.Title,
            PublicPath = "/etkinlikler/" + e.Slug,
            StartsAt = e.StartDate,
            SessionCount = 1,
            Location = e.Location,
            Capacity = e.Participation == ParticipationType.Registration ? e.Capacity : null,
            AcceptsRegistrations = e.Participation != ParticipationType.None,
            DepositAmount = e.Participation == ParticipationType.Registration ? e.DepositAmount : null,
            IsPublished = e.IsPublished,
            MinParticipants = e.MinParticipants,
            DecisionAt = ActivityRules.DecisionAt(e, e.StartDate),
            GoAheadAt = e.GoAheadAt,
            CancelledAt = e.CancelledAt,
            CancellationMessage = e.CancellationMessage
        };
    }

    private async Task<IReadOnlyList<IRegistration>> GetRegistrationsAsync(RegistrationTarget target, int id)
    {
        return target == RegistrationTarget.Workshop
            ? await _workshops.GetRegistrationsAsync(id)
            : await _events.GetRegistrationsAsync(id);
    }

    private async Task<IRegistration?> GetRegistrationAsync(RegistrationTarget target, int id, int registrationId)
    {
        return target == RegistrationTarget.Workshop
            ? await _workshops.GetRegistrationAsync(id, registrationId)
            : await _events.GetRegistrationAsync(id, registrationId);
    }

    private Task<bool> HasActiveAsync(RegistrationTarget target, int id, string email)
    {
        return target == RegistrationTarget.Workshop
            ? _workshops.HasActiveRegistrationAsync(id, email)
            : _events.HasActiveRegistrationAsync(id, email);
    }

    private async Task<IReadOnlyList<IRegistration>> PromoteAsync(RegistrationTarget target, int id, int? capacity)
    {
        return target == RegistrationTarget.Workshop
            ? await _workshops.PromoteWaitlistAsync(id, capacity)
            : await _events.PromoteWaitlistAsync(id, capacity);
    }

    private Task SaveAsync(RegistrationTarget target)
    {
        return target == RegistrationTarget.Workshop ? _workshops.SaveAsync() : _events.SaveAsync();
    }
}
