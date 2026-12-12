using System.Net.Mail;
using System.Text.Json;
using KirmiziFil.Business.Notifications;
using KirmiziFil.DataAccess.Repositories;
using KirmiziFil.Dto;
using KirmiziFil.Entities;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace KirmiziFil.Business.Services;

/// <summary>Toplantı notları, etkinlik raporları, kararların takibi ve şablonlar.</summary>
public interface IMeetingService
{
    Task<PagedResultDto<MeetingListItemDto>> GetPageAsync(MeetingKind? kind, int? year, string? search, int page, int pageSize = 30);

    Task<List<int>> GetYearsAsync();

    Task<MeetingDto?> GetAsync(int id);

    Task<PagedResultDto<MeetingDecisionDto>> GetDecisionsAsync(DecisionFilter filter, int? year, int page, int pageSize = 40);

    /// <summary>Durumu belli olmayan karar sayısı (panel menüsündeki sayı).</summary>
    Task<int> CountUnclearAsync();

    /// <summary>Rapor yazılabilecek atölye/kurs/etkinlikler (son 4 ay ve önümüzdeki 2 hafta).</summary>
    Task<List<MeetingActivityOptionDto>> GetActivityOptionsAsync();

    Task<MeetingActivityInfoDto?> GetActivityInfoAsync(string? key);

    Task<List<PanelPersonDto>> GetPanelPeopleAsync();

    Task<OperationResultDto> SaveAsync(int? id, MeetingEditDto dto, int userId);

    Task<OperationResultDto> DeleteAsync(int id);

    /// <summary>Kararın durumunu değiştirir. Başarılıysa Id toplantının kimliğidir.</summary>
    Task<OperationResultDto> SetDecisionStatusAsync(int decisionId, DecisionStatus status, string? note, int userId);

    /// <summary>E-postası olan katılımcılara notu gönderir.</summary>
    Task<OperationResultDto> EmailParticipantsAsync(int id);

    /// <summary>Durumu belli olmayan kararlar için yöneticilere, izinli editörlere ve sorumluya hatırlatma (her karar için haftada en fazla bir).</summary>
    Task<int> SendFollowUpsAsync();

    // ---- Şablonlar

    Task<List<MeetingTemplateDto>> GetTemplatesAsync();

    Task<MeetingTemplateDto?> GetTemplateAsync(int id);

    Task<OperationResultDto> SaveTemplateAsync(int? id, MeetingTemplateDto dto);

    Task<OperationResultDto> DeleteTemplateAsync(int id);

    /// <summary>Toplantının türü, başlığı, yeri, gündemi ve katılımcılarıyla şablon oluşturur.</summary>
    Task<OperationResultDto> SaveAsTemplateAsync(int meetingId);

    /// <summary>Hiç şablon yoksa önerilenleri ekler.</summary>
    Task<int> AddSuggestedTemplatesAsync();
}

public class MeetingService : IMeetingService
{
    private const int MaxParticipants = 80;
    private const int MaxDecisions = 60;
    private static readonly TimeSpan ReminderInterval = TimeSpan.FromDays(7);

    private readonly IMeetingRepository _meetings;
    private readonly UserManager<AppUser> _users;
    private readonly INotificationService _notifications;
    private readonly INotificationCenter _center;

    public MeetingService(IMeetingRepository meetings, UserManager<AppUser> users, INotificationService notifications, INotificationCenter center)
    {
        _meetings = meetings;
        _users = users;
        _notifications = notifications;
        _center = center;
    }

    public async Task<PagedResultDto<MeetingListItemDto>> GetPageAsync(MeetingKind? kind, int? year, string? search, int page, int pageSize = 30)
    {
        page = Math.Max(1, page);
        var (items, total) = await _meetings.GetPageAsync(kind, year, search, (page - 1) * pageSize, pageSize);

        return new PagedResultDto<MeetingListItemDto>
        {
            Page = page,
            PageSize = pageSize,
            TotalCount = total,
            Items = items.Select(m => new MeetingListItemDto
            {
                Id = m.Id,
                Kind = m.Kind,
                Title = m.Title,
                StartsAt = m.StartsAt,
                Location = m.Location,
                Organization = m.Organization,
                PresentCount = m.Participants.Count(p => p.IsPresent),
                DecisionCount = m.Decisions.Count,
                DoneCount = m.Decisions.Count(d => d.Status == DecisionStatus.Done),
                UnclearCount = m.Decisions.Count(d => DecisionStatuses.IsUnclear(d.Status, d.DueDate, m.StartsAt))
            }).ToList()
        };
    }

    public Task<List<int>> GetYearsAsync() => _meetings.GetYearsAsync();

    public async Task<MeetingDto?> GetAsync(int id)
    {
        var m = await _meetings.GetAsync(id);
        return m is null ? null : ToDto(m);
    }

    public async Task<PagedResultDto<MeetingDecisionDto>> GetDecisionsAsync(DecisionFilter filter, int? year, int page, int pageSize = 40)
    {
        page = Math.Max(1, page);
        var (items, total) = await _meetings.GetDecisionsAsync(filter, year, DecisionStatuses.UnclearBefore, (page - 1) * pageSize, pageSize);

        return new PagedResultDto<MeetingDecisionDto>
        {
            Page = page,
            PageSize = pageSize,
            TotalCount = total,
            Items = items.Select(d => ToDto(d, d.Meeting!)).ToList()
        };
    }

    public Task<int> CountUnclearAsync() => _meetings.CountUnclearAsync(DecisionStatuses.UnclearBefore);

    public async Task<List<MeetingActivityOptionDto>> GetActivityOptionsAsync()
    {
        var options = await _meetings.GetActivityOptionsAsync(DateTime.Today.AddMonths(-4), DateTime.Today.AddDays(15));

        return options.Select(o => new MeetingActivityOptionDto(
            (o.IsEvent ? "e-" : "w-") + o.Id,
            o.Title,
            o.Start,
            o.IsEvent ? "Etkinlik" : o.IsCourse ? "Kurs" : "Atölye")).ToList();
    }

    public async Task<MeetingActivityInfoDto?> GetActivityInfoAsync(string? key)
    {
        if (!TryParseActivity(key, out var isEvent, out var activityId))
        {
            return null;
        }

        var info = await _meetings.GetActivityCountsAsync(isEvent, activityId);
        return info is { } i ? new MeetingActivityInfoDto(key!, i.Title, i.Start, i.Location) : null;
    }

    public async Task<List<PanelPersonDto>> GetPanelPeopleAsync()
    {
        var now = DateTimeOffset.Now;

        return (await _users.Users.AsNoTracking()
                .Where(u => u.LockoutEnd == null || u.LockoutEnd < now)
                .OrderBy(u => u.DisplayName)
                .Select(u => new { u.Id, u.DisplayName, u.UserName, u.Email })
                .ToListAsync())
            .Select(u => new PanelPersonDto(u.Id, string.IsNullOrWhiteSpace(u.DisplayName) ? u.UserName ?? "" : u.DisplayName, u.Email))
            .ToList();
    }

    public async Task<OperationResultDto> SaveAsync(int? id, MeetingEditDto dto, int userId)
    {
        var errors = new List<string>();
        var participants = CleanParticipants(dto.Participants, errors);
        var decisions = dto.Decisions.Where(d => !string.IsNullOrWhiteSpace(d.Text)).ToList();

        if (decisions.Count > MaxDecisions) errors.Add($"En fazla {MaxDecisions} karar eklenebilir.");
        if (dto.StartsAt == default) errors.Add("Tarih ve saati seç.");
        if (dto.EndsAt is DateTime end && end < dto.StartsAt) errors.Add("Bitiş, başlangıçtan önce olamaz.");
        if ((dto.Agenda?.Length ?? 0) > 4000) errors.Add("Gündem çok uzun (en fazla 4000 karakter).");
        if ((dto.Notes?.Length ?? 0) > 20000) errors.Add("Notlar çok uzun (en fazla 20000 karakter).");

        // Etkinlik raporu: seçilen etkinliğin kayıt ve yoklama sayıları
        (int Registered, int? Attended, string Title, DateTime? Start, string? Location)? activity = null;
        var isEvent = false;
        var activityId = 0;

        if (dto.Kind == MeetingKind.ActivityReport && TryParseActivity(dto.ActivityKey, out isEvent, out activityId))
        {
            activity = await _meetings.GetActivityCountsAsync(isEvent, activityId);

            if (activity is null)
            {
                errors.Add("Seçilen etkinlik bulunamadı.");
            }
        }

        var title = (dto.Title ?? "").Trim();

        if (title.Length == 0 && activity is { } a)
        {
            title = $"{a.Title} – değerlendirme";
        }

        if (title.Length == 0) errors.Add("Toplantıya bir başlık yaz.");

        if (errors.Count > 0)
        {
            return OperationResultDto.Fail(errors);
        }

        Meeting meeting;

        if (id is int existing)
        {
            var found = await _meetings.GetAsync(existing);

            if (found is null)
            {
                return OperationResultDto.Fail("Toplantı bulunamadı.");
            }

            meeting = found;
        }
        else
        {
            meeting = new Meeting { CreatedAt = DateTime.Now, CreatedByUserId = userId };
            _meetings.Add(meeting);
        }

        meeting.Kind = dto.Kind;
        meeting.Title = Clip(title, 150)!;
        meeting.StartsAt = dto.StartsAt;
        meeting.EndsAt = dto.EndsAt;
        meeting.Location = Clip(dto.Location?.Trim(), 150);
        meeting.Organization = dto.Kind == MeetingKind.External ? Clip(dto.Organization?.Trim(), 150) : null;
        meeting.Agenda = Empty(dto.Agenda);
        meeting.Notes = Empty(dto.Notes);
        meeting.UpdatedAt = DateTime.Now;

        meeting.WorkshopId = activity is not null && !isEvent ? activityId : null;
        meeting.EventId = activity is not null && isEvent ? activityId : null;
        meeting.RegisteredCount = activity?.Registered;
        meeting.AttendedCount = activity?.Attended;

        // Katılımcılar: listeyi baştan yaz
        _meetings.RemoveRange(meeting.Participants.ToList());
        meeting.Participants.Clear();
        meeting.Participants.AddRange(participants.Select((p, i) => new MeetingParticipant
        {
            Name = p.Name,
            Email = p.Email,
            Role = p.Role,
            UserId = p.UserId,
            IsPresent = p.IsPresent,
            SortOrder = i
        }));

        // Kararlar: var olanı güncelle (durum geçmişi korunur), yenileri ekle, çıkarılanı sil
        var keep = new List<MeetingDecision>();

        for (var i = 0; i < decisions.Count; i++)
        {
            var d = decisions[i];
            var decision = d.Id is int decisionId ? meeting.Decisions.FirstOrDefault(x => x.Id == decisionId) : null;

            if (decision is null)
            {
                decision = new MeetingDecision();
                meeting.Decisions.Add(decision);
            }

            var owner = Clip(d.Owner?.Trim(), 100);
            var dueChanged = decision.DueDate != d.DueDate?.Date;

            decision.Text = Clip(d.Text.Trim(), 500)!;
            decision.Owner = owner;
            decision.OwnerUserId = owner is null ? null : participants.FirstOrDefault(p => p.UserId is not null && string.Equals(p.Name, owner, StringComparison.CurrentCultureIgnoreCase))?.UserId;
            decision.DueDate = d.DueDate?.Date;
            decision.SortOrder = i;

            // Son tarih ertelendiyse hatırlatma yeniden başlasın
            if (dueChanged) decision.LastReminderAt = null;

            if (decision.Status != d.Status)
            {
                decision.Status = d.Status;
                decision.StatusChangedAt = DateTime.Now;
                decision.StatusChangedByUserId = userId;
            }

            decision.StatusNote = Clip(d.StatusNote?.Trim(), 300);
            keep.Add(decision);
        }

        var removed = meeting.Decisions.Where(x => !keep.Contains(x)).ToList();
        _meetings.RemoveRange(removed);
        removed.ForEach(x => meeting.Decisions.Remove(x));

        await _meetings.SaveAsync();
        return OperationResultDto.Ok(meeting.Id);
    }

    public async Task<OperationResultDto> DeleteAsync(int id)
    {
        var meeting = await _meetings.GetAsync(id);

        if (meeting is null)
        {
            return OperationResultDto.Fail("Toplantı bulunamadı.");
        }

        _meetings.Remove(meeting);
        await _meetings.SaveAsync();
        return OperationResultDto.Ok($"“{meeting.Title}” silindi.");
    }

    public async Task<OperationResultDto> SetDecisionStatusAsync(int decisionId, DecisionStatus status, string? note, int userId)
    {
        var decision = await _meetings.GetDecisionAsync(decisionId);

        if (decision is null)
        {
            return OperationResultDto.Fail("Karar bulunamadı.");
        }

        if (!Enum.IsDefined(status))
        {
            return OperationResultDto.Fail("Durum geçerli değil.");
        }

        if (decision.Status != status)
        {
            decision.Status = status;
            decision.StatusChangedAt = DateTime.Now;
            decision.StatusChangedByUserId = userId;
        }

        if (note is not null)
        {
            decision.StatusNote = Clip(note.Trim(), 300) is { Length: > 0 } n ? n : null;
        }

        await _meetings.SaveAsync();
        return OperationResultDto.Ok(decision.MeetingId);
    }

    public async Task<OperationResultDto> EmailParticipantsAsync(int id)
    {
        var meeting = await _meetings.GetAsync(id);

        if (meeting is null)
        {
            return OperationResultDto.Fail("Toplantı bulunamadı.");
        }

        var dto = ToDto(meeting);
        var recipients = dto.Participants
            .Where(p => !string.IsNullOrWhiteSpace(p.Email))
            .GroupBy(p => p.Email!.Trim().ToLowerInvariant())
            .Select(g => g.First())
            .ToList();

        if (recipients.Count == 0)
        {
            return OperationResultDto.Fail("Katılımcıların hiçbirinin e-posta adresi yok. Düzenle'den e-posta ekleyebilirsin.");
        }

        var body = MeetingText.Build(dto, whatsapp: false);
        var subject = $"{dto.KindName}: {dto.Title}";
        var intro = $"{MeetingText.When(dto)} tarihli toplantının notlarını aşağıda bulabilirsin.";
        var sent = 0;

        foreach (var p in recipients)
        {
            if (await _notifications.MeetingNotesAsync(p.Email!.Trim(), p.Name, subject, intro, body, p.UserId is null ? null : $"/admin/toplantilar/{id}"))
            {
                sent++;
            }
        }

        if (sent == 0)
        {
            return OperationResultDto.Fail("E-postalar gönderilemedi. E-posta ayarlarını kontrol et ya da biraz sonra yeniden dene.");
        }

        meeting.EmailedAt = DateTime.Now;
        await _meetings.SaveAsync();

        var failed = recipients.Count - sent;
        return OperationResultDto.Ok($"{sent} kişiye gönderildi." + (failed > 0 ? $" {failed} kişiye gönderilemedi." : ""));
    }

    public async Task<int> SendFollowUpsAsync()
    {
        var now = DateTime.Now;
        var due = await _meetings.GetDueForReminderAsync(DecisionStatuses.UnclearBefore, now - ReminderInterval);

        if (due.Count == 0)
        {
            return 0;
        }

        // Yöneticilere ve Toplantılar izni olan editörlere tek özet
        var sample = string.Join(" · ", due.Take(3).Select(d => Short(d.Text, 60)));
        await _center.NotifyAsync(new NotificationRequest(
            NotificationType.MeetingFollowUp,
            due.Count == 1 ? "Bir kararın durumu belli değil" : $"{due.Count} kararın durumu belli değil",
            sample + (due.Count > 3 ? $" ve {due.Count - 3} karar daha" : "") + ". Yapıldı mı, sürüyor mu? Durumunu güncelle.",
            "/admin/toplantilar/kararlar?durum=belirsiz",
            "meeting-followup"));

        // Sorumlu panel kullanıcısına kendi kararları
        foreach (var group in due.Where(d => d.OwnerUserId is not null).GroupBy(d => d.OwnerUserId!.Value))
        {
            var first = group.First();
            await _center.NotifyAsync(new NotificationRequest(
                NotificationType.MeetingFollowUp,
                group.Count() == 1 ? "Sorumlu olduğun kararın durumu belli değil" : $"Sorumlu olduğun {group.Count()} kararın durumu belli değil",
                group.Count() == 1
                    ? $"{Short(first.Text, 120)} ({first.Meeting?.Title})"
                    : string.Join(" · ", group.Take(3).Select(d => Short(d.Text, 60))),
                group.Count() == 1 ? $"/admin/toplantilar/{first.MeetingId}#kararlar" : "/admin/toplantilar/kararlar?durum=belirsiz",
                "meeting-followup-own",
                UserIds: [group.Key]));
        }

        due.ForEach(d => d.LastReminderAt = now);
        await _meetings.SaveAsync();
        return due.Count;
    }

    // ---------------- Şablonlar ----------------

    public async Task<List<MeetingTemplateDto>> GetTemplatesAsync()
    {
        return (await _meetings.GetTemplatesAsync()).Select(ToDto).ToList();
    }

    public async Task<MeetingTemplateDto?> GetTemplateAsync(int id)
    {
        var template = await _meetings.GetTemplateAsync(id);
        return template is null ? null : ToDto(template);
    }

    public async Task<OperationResultDto> SaveTemplateAsync(int? id, MeetingTemplateDto dto)
    {
        var errors = new List<string>();
        var name = (dto.Name ?? "").Trim();
        var participants = CleanParticipants(dto.Participants, errors);

        if (name.Length == 0) errors.Add("Şablona bir ad ver (örn. Aylık gönüllü toplantısı).");
        if ((dto.Agenda?.Length ?? 0) > 4000) errors.Add("Gündem çok uzun (en fazla 4000 karakter).");
        if ((dto.NotesOutline?.Length ?? 0) > 4000) errors.Add("Not iskeleti çok uzun (en fazla 4000 karakter).");

        if (errors.Count > 0)
        {
            return OperationResultDto.Fail(errors);
        }

        MeetingTemplate? template;

        if (id is int existing)
        {
            template = await _meetings.GetTemplateAsync(existing);

            if (template is null)
            {
                return OperationResultDto.Fail("Şablon bulunamadı.");
            }
        }
        else
        {
            template = new MeetingTemplate { CreatedAt = DateTime.Now, SortOrder = (await _meetings.GetTemplatesAsync()).Count };
            _meetings.Add(template);
        }

        Apply(template, name, dto.Kind, dto.Title, dto.Location, dto.Agenda, dto.NotesOutline, participants);
        await _meetings.SaveAsync();
        return OperationResultDto.Ok(template.Id);
    }

    public async Task<OperationResultDto> DeleteTemplateAsync(int id)
    {
        var template = await _meetings.GetTemplateAsync(id);

        if (template is null)
        {
            return OperationResultDto.Fail("Şablon bulunamadı.");
        }

        _meetings.Remove(template);
        await _meetings.SaveAsync();
        return OperationResultDto.Ok($"“{template.Name}” şablonu silindi.");
    }

    public async Task<OperationResultDto> SaveAsTemplateAsync(int meetingId)
    {
        var meeting = await _meetings.GetAsync(meetingId);

        if (meeting is null)
        {
            return OperationResultDto.Fail("Toplantı bulunamadı.");
        }

        var template = new MeetingTemplate { CreatedAt = DateTime.Now, SortOrder = (await _meetings.GetTemplatesAsync()).Count };
        var participants = meeting.Participants.Select(p => new MeetingParticipantDto { Name = p.Name, Email = p.Email, Role = p.Role, UserId = p.UserId }).ToList();

        // Etkinlik raporunun başlığı etkinliğe özel; şablonda boş kalsın
        var title = meeting.Kind == MeetingKind.ActivityReport ? null : meeting.Title;

        Apply(template, Clip(meeting.Title, 100)!, meeting.Kind, title, meeting.Location, meeting.Agenda, null, participants);
        _meetings.Add(template);
        await _meetings.SaveAsync();
        return OperationResultDto.Ok(template.Id);
    }

    public async Task<int> AddSuggestedTemplatesAsync()
    {
        if ((await _meetings.GetTemplatesAsync()).Count > 0)
        {
            return 0;
        }

        var now = DateTime.Now;
        var suggested = new[]
        {
            ("Aylık ekip toplantısı", MeetingKind.Team, "Aylık ekip toplantısı",
                "Geçen toplantının kararları: ne oldu?\nBu ayın programı\nGönüllüler ve vardiyalar\nBütçe ve harcamalar\nDuyurular",
                "Geçen kararlar:\n\nProgram:\n\nGönüllüler:\n\nBütçe:\n\nDiğer:"),
            ("Gönüllü toplantısı", MeetingKind.Team, "Gönüllü toplantısı",
                "Tanışma ve yeni gönüllüler\nÖnümüzdeki etkinlikler ve görev dağılımı\nVardiyalar\nÖneriler ve sorunlar",
                "Yeni gönüllüler:\n\nGörev dağılımı:\n\nÖneriler:"),
            ("Etkinlik sonrası değerlendirme", MeetingKind.ActivityReport, null,
                "Katılım ve geri bildirimler\nNe iyi gitti?\nNe geliştirilebilir?\nMalzeme ve bütçe\nTekrar yapılsın mı?",
                "Katılım ve geri bildirimler:\n\nİyi gidenler:\n\nGeliştirilecekler:\n\nMalzeme ve bütçe:\n\nSonuç:"),
            ("Dış görüşme", MeetingKind.External, null,
                "Tanışma ve kurumların tanıtımı\nİş birliği fikri\nBeklentiler (iki taraf)\nSonraki adımlar",
                "Karşı tarafın beklentileri:\n\nBizim önerimiz:\n\nSonraki adımlar:")
        };

        var order = 0;

        foreach (var (name, kind, title, agenda, outline) in suggested)
        {
            var template = new MeetingTemplate { CreatedAt = now, SortOrder = order++ };
            Apply(template, name, kind, title, null, agenda, outline, new List<MeetingParticipantDto>());
            _meetings.Add(template);
        }

        await _meetings.SaveAsync();
        return suggested.Length;
    }

    // ---------------- Yardımcılar ----------------

    private static void Apply(MeetingTemplate t, string name, MeetingKind kind, string? title, string? location, string? agenda, string? outline, List<MeetingParticipantDto> participants)
    {
        t.Name = Clip(name, 100)!;
        t.Kind = kind;
        t.Title = Clip(title?.Trim(), 150);
        t.Location = Clip(location?.Trim(), 150);
        t.Agenda = Empty(agenda);
        t.NotesOutline = Empty(outline);
        t.ParticipantsJson = participants.Count == 0 ? null : JsonSerializer.Serialize(participants);
    }

    private static List<MeetingParticipantDto> CleanParticipants(IEnumerable<MeetingParticipantDto> rows, List<string> errors)
    {
        var participants = rows
            .Where(p => !string.IsNullOrWhiteSpace(p.Name))
            .Select(p => new MeetingParticipantDto
            {
                Name = Clip(p.Name.Trim(), 100)!,
                Email = Clip(p.Email?.Trim(), 256),
                Role = Clip(p.Role?.Trim(), 100),
                UserId = p.UserId,
                IsPresent = p.IsPresent
            }).ToList();

        foreach (var p in participants.Where(p => p.Email is not null && !IsEmail(p.Email)))
        {
            errors.Add($"{p.Name} için e-posta adresi geçerli değil.");
        }

        if (participants.Count > MaxParticipants) errors.Add($"En fazla {MaxParticipants} katılımcı eklenebilir.");

        return participants;
    }

    private static MeetingTemplateDto ToDto(MeetingTemplate t)
    {
        List<MeetingParticipantDto> participants;

        try
        {
            participants = string.IsNullOrEmpty(t.ParticipantsJson)
                ? new()
                : JsonSerializer.Deserialize<List<MeetingParticipantDto>>(t.ParticipantsJson) ?? new();
        }
        catch (JsonException)
        {
            participants = new();
        }

        return new MeetingTemplateDto
        {
            Id = t.Id,
            Name = t.Name,
            Kind = t.Kind,
            Title = t.Title,
            Location = t.Location,
            Agenda = t.Agenda,
            NotesOutline = t.NotesOutline,
            Participants = participants
        };
    }

    private static MeetingDecisionDto ToDto(MeetingDecision d, Meeting m) => new()
    {
        Id = d.Id,
        Text = d.Text,
        Owner = d.Owner,
        DueDate = d.DueDate,
        Status = d.Status,
        StatusNote = d.StatusNote,
        StatusChangedAt = d.StatusChangedAt,
        MeetingId = m.Id,
        MeetingTitle = m.Title,
        MeetingDate = m.StartsAt
    };

    private static MeetingDto ToDto(Meeting m) => new()
    {
        Id = m.Id,
        Kind = m.Kind,
        Title = m.Title,
        StartsAt = m.StartsAt,
        EndsAt = m.EndsAt,
        Location = m.Location,
        Organization = m.Organization,
        ActivityKey = m.EventId is int e ? $"e-{e}" : m.WorkshopId is int w ? $"w-{w}" : null,
        ActivityTitle = m.Event?.Title ?? m.Workshop?.Title,
        ActivityAdminPath = m.Event is not null ? $"/admin/etkinlikler/{m.Event.Id}"
            : m.Workshop is not null ? $"/admin/{ActivityKinds.AdminSlug(RegistrationTarget.Workshop, m.Workshop.Kind == WorkshopKind.Course)}/{m.Workshop.Id}"
            : null,
        RegisteredCount = m.RegisteredCount,
        AttendedCount = m.AttendedCount,
        Agenda = m.Agenda,
        Notes = m.Notes,
        UpdatedAt = m.UpdatedAt,
        EmailedAt = m.EmailedAt,
        Participants = m.Participants.Select(p => new MeetingParticipantDto
        {
            Name = p.Name,
            Email = p.Email,
            Role = p.Role,
            UserId = p.UserId,
            IsPresent = p.IsPresent
        }).ToList(),
        Decisions = m.Decisions.Select(d => ToDto(d, m)).ToList()
    };

    private static bool TryParseActivity(string? key, out bool isEvent, out int id)
    {
        isEvent = false;
        id = 0;

        if (string.IsNullOrWhiteSpace(key) || key.Length < 3 || key[1] != '-' || (key[0] != 'e' && key[0] != 'w'))
        {
            return false;
        }

        isEvent = key[0] == 'e';
        return int.TryParse(key[2..], out id) && id > 0;
    }

    private static bool IsEmail(string value)
    {
        return MailAddress.TryCreate(value, out var address) && address.Address == value && value.Contains('.');
    }

    private static string Short(string value, int max) => value.Length <= max ? value : value[..(max - 1)] + "…";

    private static string? Clip(string? value, int max) =>
        string.IsNullOrEmpty(value) ? null : value.Length > max ? value[..max] : value;

    private static string? Empty(string? value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim();
}
