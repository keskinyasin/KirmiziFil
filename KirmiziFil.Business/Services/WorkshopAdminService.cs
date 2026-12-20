using KirmiziFil.Business.Content;
using KirmiziFil.Business.Notifications;
using KirmiziFil.Business.Translation;
using KirmiziFil.DataAccess.Repositories;
using KirmiziFil.Dto;
using KirmiziFil.Entities;

namespace KirmiziFil.Business.Services;

public class WorkshopAdminService : IWorkshopAdminService
{
    private const int MaxSessions = 30;

    private readonly IWorkshopRepository _repository;
    private readonly INotificationService _notifications;
    private readonly IReviewNotifier _reviews;
    private readonly IPaymentService _payments;
    private readonly ITranslationService _translation;
    private readonly ISiteContentService _siteContent;

    public WorkshopAdminService(IWorkshopRepository repository, INotificationService notifications, IReviewNotifier reviews,
        IPaymentService payments, ITranslationService translation, ISiteContentService siteContent)
    {
        _translation = translation;
        _siteContent = siteContent;
        _repository = repository;
        _notifications = notifications;
        _reviews = reviews;
        _payments = payments;
    }

    public async Task<IReadOnlyList<WorkshopAdminListItemDto>> GetAllAsync(ContentActorDto actor, WorkshopKind kind = WorkshopKind.Workshop)
    {
        var workshops = await _repository.GetAllForAdminAsync(kind);
        var counts = await _repository.GetRegistrationCountsAsync(workshops.Select(w => w.Id));

        return workshops.Select(w =>
        {
            var c = counts.GetValueOrDefault(w.Id);

            return new WorkshopAdminListItemDto
            {
                Id = w.Id,
                Title = w.Title,
                HasEnglish = !string.IsNullOrWhiteSpace(w.TitleEn),
                Slug = w.Slug,
                ImageUrl = w.ImageUrl,
                State = ReviewWorkflow.StateOf(w),
                FirstSession = w.Sessions.Count > 0 ? w.Sessions.Min(s => s.StartDate) : null,
                LastSession = w.Sessions.Count > 0 ? w.Sessions.Max(s => s.EndDate) : null,
                SessionCount = w.Sessions.Count,
                Capacity = w.Capacity,
                Confirmed = c.Confirmed,
                Waitlisted = c.Waitlisted,
                CanEdit = ReviewWorkflow.CanEdit(w, actor),
                IsCancelled = w.CancelledAt is not null,
                Kind = w.Kind
            };
        }).ToList();
    }

    public async Task<WorkshopEditorDto?> GetForEditAsync(int id, ContentActorDto actor)
    {
        var w = await _repository.GetByIdAsync(id);

        if (w is null)
        {
            return null;
        }

        var c = (await _repository.GetRegistrationCountsAsync(new[] { id })).GetValueOrDefault(id);

        return new WorkshopEditorDto
        {
            Id = w.Id,
            State = ReviewWorkflow.StateOf(w),
            ReviewNote = w.ReviewNote,
            SubmittedAt = w.SubmittedAt,
            CanEdit = ReviewWorkflow.CanEdit(w, actor),
            Confirmed = c.Confirmed,
            Waitlisted = c.Waitlisted,
            Item = new WorkshopEditDto
            {
                Kind = w.Kind,
                Level = w.Level,
                AgeGroup = w.AgeGroup,
                Prerequisites = w.Prerequisites,
                InstallmentCount = w.InstallmentCount,
                PricingNote = w.PricingNote,
                CertificateEnabled = w.CertificateEnabled,
                CertificateMinAttendance = w.CertificateMinAttendance,
                Title = w.DisplayTitle ?? w.Title,
                Slug = w.Slug,
                Summary = w.Summary,
                Description = w.Description,
                Instructor = w.Instructor,
                Location = w.Location,
                Price = w.Price,
                DepositAmount = w.DepositAmount,
                Capacity = w.Capacity,
                ImageUrl = w.ImageUrl,
                ImageContain = w.ImageContain,
                ImageFocus = w.ImageFocus,
                Sessions = w.Sessions
                    .OrderBy(s => s.StartDate)
                    .Select(s => new WorkshopSessionDto { Id = s.Id, StartDate = s.StartDate, EndDate = s.EndDate, Topic = s.Topic, TopicEn = s.TopicEn })
                    .ToList(),
                MinParticipants = w.MinParticipants,
                DecisionHoursBefore = w.DecisionHoursBefore,
                English = new EnglishTextDto
                {
                    Title = w.TitleEn,
                    Summary = w.SummaryEn,
                    Description = w.DescriptionEn,
                    Location = w.LocationEn,
                    AgeGroup = w.AgeGroupEn,
                    Prerequisites = w.PrerequisitesEn,
                    PricingNote = w.PricingNoteEn
                }
            }
        };
    }

    public async Task<OperationResultDto> CreateAsync(WorkshopEditDto dto, ContentSaveAction action, ContentActorDto actor)
    {
        var workshop = new Workshop { CreatedByUserId = actor.UserId, Kind = dto.Kind };

        var error = await ApplyAsync(workshop, dto, null, default)
                    ?? ReviewWorkflow.Apply(workshop, action, null, actor);

        if (error is not null)
        {
            return OperationResultDto.Fail(error);
        }

        await _repository.AddAsync(workshop);
        await _reviews.AfterContentSaveAsync(ShareTarget.Workshop, workshop.Id, workshop.Title, workshop.CreatedByUserId,
            action, null, actor, wasPending: false, isCourse: workshop.Kind == WorkshopKind.Course);
        return OperationResultDto.Ok(workshop.Id);
    }

    public async Task<OperationResultDto> UpdateAsync(
        int id, WorkshopEditDto dto, ContentSaveAction action, string? reviewNote, ContentActorDto actor)
    {
        var workshop = await _repository.GetByIdAsync(id);

        if (workshop is null)
        {
            return OperationResultDto.Fail("Atölye bulunamadı.");
        }

        if (!ReviewWorkflow.CanEdit(workshop, actor))
        {
            var noun = workshop.Kind == WorkshopKind.Course ? "kursu" : "atölyeyi";
            return OperationResultDto.Fail($"Bu {noun} düzenleme yetkin yok. Yayındakileri yalnızca yöneticiler düzenleyebilir.");
        }

        var counts = (await _repository.GetRegistrationCountsAsync(new[] { id })).GetValueOrDefault(id);
        var wasPending = !workshop.IsPublished && workshop.ReviewStatus == ContentReviewStatus.PendingReview;

        var error = await ApplyAsync(workshop, dto, id, counts)
                    ?? ReviewWorkflow.Apply(workshop, action, reviewNote, actor);

        if (error is not null)
        {
            return OperationResultDto.Fail(error);
        }

        await _repository.SaveAsync();
        await _reviews.AfterContentSaveAsync(ShareTarget.Workshop, workshop.Id, workshop.Title, workshop.CreatedByUserId,
            action, reviewNote, actor, wasPending, isCourse: workshop.Kind == WorkshopKind.Course);

        // Kontenjan arttıysa ya da sınırsız olduysa bekleme listesindekiler sırayla onaylanır.
        var promoted = await _repository.PromoteWaitlistAsync(id, workshop.Capacity);

        if (promoted.Count > 0)
        {
            var activity = new ActivityInfo(RegistrationTarget.Workshop, workshop.Id, workshop.Title,
                ActivityKinds.PublicPath(workshop.Kind, workshop.Slug),
                workshop.Sessions.Min(s => s.StartDate), workshop.Location, workshop.Kind == WorkshopKind.Course);

            await _payments.StartAsync(activity, promoted);
            await _notifications.PromotedAsync(activity, promoted);
        }

        return new OperationResultDto
        {
            Succeeded = true,
            Id = workshop.Id,
            Message = promoted.Count > 0
                ? $"Bekleme listesinden onaylandı: {string.Join(", ", promoted.Select(p => p.FullName))}."
                : null
        };
    }

    public async Task<OperationResultDto> DeleteAsync(int id, ContentActorDto actor)
    {
        var workshop = await _repository.GetByIdAsync(id);

        if (workshop is null)
        {
            return OperationResultDto.Fail("Atölye bulunamadı.");
        }

        if (!ReviewWorkflow.CanEdit(workshop, actor))
        {
            return OperationResultDto.Fail("Bunu silme yetkin yok.");
        }

        var counts = (await _repository.GetRegistrationCountsAsync(new[] { id })).GetValueOrDefault(id);

        if (counts.Confirmed + counts.Waitlisted > 0)
        {
            return OperationResultDto.Fail($"Kaydı olan bir {NounOf(workshop)} silinemez. Kayıtları korumak için yayından kaldırabilirsin.");
        }

        await _repository.DeleteAsync(workshop);
        return OperationResultDto.Ok();
    }

    public Task<int> CountPendingReviewAsync(WorkshopKind kind = WorkshopKind.Workshop)
    {
        return _repository.CountPendingReviewAsync(kind);
    }

    private static string NounOf(Workshop w) => w.Kind == WorkshopKind.Course ? "kurs" : "atölye";

    private async Task<string?> ApplyAsync(Workshop w, WorkshopEditDto dto, int? id, RegistrationCounts counts)
    {
        var sessions = dto.Sessions
            .Where(s => s.StartDate != default)
            .OrderBy(s => s.StartDate)
            .ToList();

        if (sessions.Count == 0)
        {
            return "En az bir oturum (tarih ve saat) ekle.";
        }

        if (sessions.Count > MaxSessions)
        {
            return $"En fazla {MaxSessions} oturum eklenebilir.";
        }

        if (sessions.Any(s => (s.Topic?.Trim().Length ?? 0) > 200))
        {
            return "Ders konusu en fazla 200 karakter olabilir.";
        }

        if (sessions.Any(s => s.EndDate <= s.StartDate))
        {
            return "Her oturumun bitiş saati başlangıçtan sonra olmalı.";
        }

        if (dto.Capacity is not null && dto.Capacity < 1)
        {
            return "Kontenjan en az 1 olmalı (sınırsızsa \"Sınırsız\"ı işaretle).";
        }
        else if (dto.Capacity < counts.Confirmed)
        {
            return $"Bu {(w.Kind == WorkshopKind.Course ? "kursta" : "atölyede")} {counts.Confirmed} onaylı kayıt var; kontenjan bunun altına düşürülemez.";
        }

        var isCourse = w.Kind == WorkshopKind.Course;

        if (dto.InstallmentCount is not null && (dto.InstallmentCount < 2 || dto.InstallmentCount > 24))
        {
            return "Taksit sayısı 2 ile 24 arasında olmalı (taksit yoksa boş bırak).";
        }

        if (isCourse && dto.CertificateEnabled && dto.CertificateMinAttendance is not null
            && (dto.CertificateMinAttendance < 1 || dto.CertificateMinAttendance > 100))
        {
            return "Sertifika için devam oranı 1 ile 100 arasında olmalı.";
        }

        if (dto.Price < 0)
        {
            return "Ücret negatif olamaz.";
        }

        if (dto.DepositAmount is decimal deposit && deposit > 0 && dto.Price > 0 && deposit > dto.Price)
        {
            return "Rezervasyon ücreti toplam ücretten büyük olamaz (toplam ücretten düşülür).";
        }

        if (dto.DepositAmount < 0)
        {
            return "Rezervasyon ücreti negatif olamaz (yoksa boş bırak).";
        }

        var ruleError = ValidateMinimum(dto.MinParticipants, dto.DecisionHoursBefore, dto.Capacity);

        if (ruleError is not null)
        {
            return ruleError;
        }

        // Başlıkta Enter ile satır başı: Title tek satır, satırlı hali DisplayTitle
        var displayTitle = TitleText.Display(dto.Title);
        dto.Title = TitleText.SingleLine(dto.Title);

        var (slug, slugError) = await ReviewWorkflow.ResolveSlugAsync(
            dto.Slug, dto.Title, candidate => _repository.SlugExistsAsync(candidate, id));

        if (slugError is not null)
        {
            return slugError;
        }

        // İngilizceyi Türkçeyle eşitle (Türkçe değiştiyse ve İngilizceye elle dokunulmadıysa ya da İngilizce boşsa)
        var en = dto.English ??= new EnglishTextDto();
        var sync = new EnglishSync()
            .Add(w.Title, dto.Title, w.TitleEn, en.Title, v => en.Title = v, v => { dto.Title = TitleText.SingleLine(v); displayTitle = null; })
            .Add(w.Summary, dto.Summary, w.SummaryEn, en.Summary, v => en.Summary = v, v => dto.Summary = v)
            .Add(w.Description, dto.Description, w.DescriptionEn, en.Description, v => en.Description = v, v => dto.Description = v)
            .Add(w.Location, dto.Location, w.LocationEn, en.Location, v => en.Location = v, v => dto.Location = v);

        if (isCourse)
        {
            sync.Add(w.AgeGroup, dto.AgeGroup, w.AgeGroupEn, en.AgeGroup, v => en.AgeGroup = v, v => dto.AgeGroup = v)
                .Add(w.Prerequisites, dto.Prerequisites, w.PrerequisitesEn, en.Prerequisites, v => en.Prerequisites = v, v => dto.Prerequisites = v)
                .Add(w.PricingNote, dto.PricingNote, w.PricingNoteEn, en.PricingNote, v => en.PricingNote = v, v => dto.PricingNote = v);

            foreach (var s in sessions)
            {
                var old = s.Id is int sid ? w.Sessions.FirstOrDefault(x => x.Id == sid) : null;
                sync.Add(old?.Topic, s.Topic, old?.TopicEn, s.TopicEn, v => s.TopicEn = v, v => s.Topic = v);
            }
        }

        await sync.ApplyAsync(_translation);

        // Yer Kırmızı Fil'in kendi adresiyse İngilizcesi her zaman Sayfa Metinleri → Etkinlik Yeri'nin İngilizcesi
        var (defaultLocation, defaultLocationEn) = await _siteContent.GetBothAsync(SiteContentKeys.DefaultLocation);

        if (SameText(dto.Location, defaultLocation))
        {
            // Kırmızı Fil'in adresi: Türkçe ve İngilizce her zaman Sayfa Metinleri'ndeki gibi (ad bir satırda, adres altında)
            dto.Location = defaultLocation;
            en.Location = defaultLocationEn;
        }

        w.Title = dto.Title.Trim();
        w.DisplayTitle = displayTitle;
        w.Slug = slug!;
        w.Summary = dto.Summary.Trim();
        w.Description = dto.Description.Trim();
        w.Instructor = Clean(dto.Instructor);
        w.Location = Clean(dto.Location);
        // Fiyatlar küsuratsız (en yakın tam liraya yuvarlanır)
        w.Price = MoneyFormat.Whole(dto.Price);
        w.DepositAmount = dto.DepositAmount > 0 ? MoneyFormat.Whole(dto.DepositAmount) : null;
        w.InstallmentCount = w.Price > 0 ? dto.InstallmentCount : null;
        w.Capacity = dto.Capacity;
        CoverImage.Apply(w, dto.ImageUrl, dto.ImageContain, dto.ImageFocus);
        ApplyMinimum(w, dto.MinParticipants, dto.DecisionHoursBefore);

        // Kursa özel alanlar (atölyede boş tutulur)
        w.Level = isCourse ? dto.Level ?? CourseLevel.AllLevels : null;
        w.AgeGroup = isCourse ? Clean(dto.AgeGroup) : null;
        w.Prerequisites = isCourse ? Clean(dto.Prerequisites) : null;
        w.PricingNote = isCourse ? Clean(dto.PricingNote) : null;
        w.CertificateEnabled = isCourse && dto.CertificateEnabled;

        // İngilizce metinler (boşsa sitede Türkçesi görünür)
        w.TitleEn = Clip(en.Title, 150);
        w.SummaryEn = Clip(en.Summary, 300);
        w.DescriptionEn = Clean(en.Description);
        w.LocationEn = Clip(en.Location, 200);
        w.AgeGroupEn = isCourse ? Clip(en.AgeGroup, 60) : null;
        w.PrerequisitesEn = isCourse ? Clip(en.Prerequisites, 500) : null;
        w.PricingNoteEn = isCourse ? Clip(en.PricingNote, 200) : null;
        w.CertificateMinAttendance = w.CertificateEnabled ? dto.CertificateMinAttendance ?? 80 : null;

        // Oturumlar Id'leriyle güncellenir: kayıtlı oturum korunur (ileride ders ders yoklama için),
        // formdan çıkarılan silinir, yeni eklenen oluşturulur.
        var keep = sessions.Where(s => s.Id is not null).Select(s => s.Id!.Value).ToHashSet();

        foreach (var removed in w.Sessions.Where(s => !keep.Contains(s.Id)).ToList())
        {
            w.Sessions.Remove(removed);
        }

        foreach (var s in sessions)
        {
            var existing = s.Id is int sid ? w.Sessions.FirstOrDefault(x => x.Id == sid) : null;

            if (existing is null)
            {
                existing = new WorkshopSession();
                w.Sessions.Add(existing);
            }

            existing.StartDate = s.StartDate;
            existing.EndDate = s.EndDate;
            existing.Topic = isCourse ? Clean(s.Topic) : null;
            existing.TopicEn = isCourse ? Clip(s.TopicEn, 200) : null;
        }

        return null;
    }

    /// <summary>Aynı yer mi? "Ad - Adres" ile "Ad↵Adres" aynı sayılır; boşluk ve büyük/küçük harf farkı önemsiz.</summary>
    private static bool SameText(string? a, string? b) =>
        string.Equals(PlaceKey(a), PlaceKey(b), StringComparison.OrdinalIgnoreCase);

    private static string PlaceKey(string? value) =>
        string.Join(" ", System.Text.RegularExpressions.Regex.Replace(value ?? "", @"\s*(?:[-–—]|\r?\n)\s*", " | ")
            .Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries));

    private static string? ValidateMinimum(int? minimum, int? hours, int? capacity)
    {
        if (minimum is null)
        {
            return null;
        }

        if (minimum < 1)
        {
            return "En az katılımcı 1 ya da daha fazla olmalı (kural istemiyorsan boş bırak).";
        }

        if (capacity is not null && minimum > capacity)
        {
            return "En az katılımcı, kontenjandan büyük olamaz.";
        }

        if (hours is not null && (hours < 1 || hours > 720))
        {
            return "Karar zamanı 1 ile 720 saat (30 gün) arasında olmalı.";
        }

        return null;
    }

    /// <summary>Kural değişince "yine de yap" ve hatırlatma bilgisi sıfırlanır; karar yeniden verilir.</summary>
    private static void ApplyMinimum(IActivity activity, int? minimum, int? hours)
    {
        var changed = activity.MinParticipants != minimum || activity.DecisionHoursBefore != hours;

        activity.MinParticipants = minimum;
        activity.DecisionHoursBefore = minimum is null ? null : hours ?? ActivityRules.DefaultDecisionHours;

        if (changed)
        {
            activity.GoAheadAt = null;
            activity.DecisionNotifiedAt = null;
        }
    }

    private static string? Clean(string? value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim();

    private static string? Clip(string? value, int max) => Clean(value) is { } v && v.Length > max ? v[..max] : Clean(value);
}
