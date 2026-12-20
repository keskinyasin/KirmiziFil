using KirmiziFil.Business.Content;
using KirmiziFil.Business.Notifications;
using KirmiziFil.Business.Translation;
using KirmiziFil.DataAccess.Repositories;
using KirmiziFil.Dto;
using KirmiziFil.Entities;

namespace KirmiziFil.Business.Services;

public class EventAdminService : IEventAdminService
{
    private readonly IEventRepository _repository;
    private readonly INotificationService _notifications;
    private readonly IReviewNotifier _reviews;
    private readonly IPaymentService _payments;
    private readonly ITranslationService _translation;
    private readonly ISiteContentService _siteContent;

    public EventAdminService(IEventRepository repository, INotificationService notifications, IReviewNotifier reviews,
        IPaymentService payments, ITranslationService translation, ISiteContentService siteContent)
    {
        _translation = translation;
        _siteContent = siteContent;
        _repository = repository;
        _notifications = notifications;
        _reviews = reviews;
        _payments = payments;
    }

    public async Task<IReadOnlyList<EventAdminListItemDto>> GetAllAsync(ContentActorDto actor)
    {
        var events = await _repository.GetAllForAdminAsync();
        var counts = await _repository.GetRegistrationCountsAsync(events.Select(e => e.Id));

        return events.Select(e =>
        {
            var c = counts.GetValueOrDefault(e.Id);

            return new EventAdminListItemDto
            {
                Id = e.Id,
                Title = e.Title,
                HasEnglish = !string.IsNullOrWhiteSpace(e.TitleEn),
                Slug = e.Slug,
                Category = e.Category,
                ImageUrl = e.ImageUrl,
                State = ReviewWorkflow.StateOf(e),
                StartDate = e.StartDate,
                Participation = e.Participation,
                Capacity = e.Capacity,
                Confirmed = c.Confirmed,
                Waitlisted = c.Waitlisted,
                CanEdit = ReviewWorkflow.CanEdit(e, actor),
                IsCancelled = e.CancelledAt is not null
            };
        }).ToList();
    }

    public async Task<EventEditorDto?> GetForEditAsync(int id, ContentActorDto actor)
    {
        var e = await _repository.GetByIdAsync(id);

        if (e is null)
        {
            return null;
        }

        var c = (await _repository.GetRegistrationCountsAsync(new[] { id })).GetValueOrDefault(id);

        return new EventEditorDto
        {
            Id = e.Id,
            State = ReviewWorkflow.StateOf(e),
            ReviewNote = e.ReviewNote,
            SubmittedAt = e.SubmittedAt,
            CanEdit = ReviewWorkflow.CanEdit(e, actor),
            Confirmed = c.Confirmed,
            Waitlisted = c.Waitlisted,
            Item = new EventEditDto
            {
                Title = e.DisplayTitle ?? e.Title,
                Slug = e.Slug,
                Category = e.Category,
                Summary = e.Summary,
                Description = e.Description,
                StartDate = e.StartDate,
                EndDate = e.EndDate,
                Location = e.Location,
                Price = e.Price,
                DepositAmount = e.DepositAmount,
                InstallmentCount = e.InstallmentCount,
                Participation = e.Participation,
                Capacity = e.Capacity,
                ImageUrl = e.ImageUrl,
                ImageContain = e.ImageContain,
                ImageFocus = e.ImageFocus,
                MinParticipants = e.MinParticipants,
                DecisionHoursBefore = e.DecisionHoursBefore,
                English = new EnglishTextDto
                {
                    Title = e.TitleEn,
                    Summary = e.SummaryEn,
                    Description = e.DescriptionEn,
                    Location = e.LocationEn
                }
            }
        };
    }

    public async Task<IReadOnlyList<string>> GetCategoriesAsync()
    {
        var categories = await _repository.GetAllCategoriesAsync();

        // "Tamir" ve "Vegan Food" sitede özel sayfalarda listelendiği için hep önerilsin.
        return categories
            .Concat(new[] { EventCategories.Repair, EventCategories.Kafe })
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .OrderBy(c => c)
            .ToList();
    }

    public async Task<OperationResultDto> CreateAsync(EventEditDto dto, ContentSaveAction action, ContentActorDto actor)
    {
        var item = new Event { CreatedByUserId = actor.UserId };

        var error = await ApplyAsync(item, dto, null, 0)
                    ?? ReviewWorkflow.Apply(item, action, null, actor);

        if (error is not null)
        {
            return OperationResultDto.Fail(error);
        }

        await _repository.AddAsync(item);
        await _reviews.AfterContentSaveAsync(ShareTarget.Event, item.Id, item.Title, item.CreatedByUserId,
            action, null, actor, wasPending: false);
        return OperationResultDto.Ok(item.Id);
    }

    public async Task<OperationResultDto> UpdateAsync(
        int id, EventEditDto dto, ContentSaveAction action, string? reviewNote, ContentActorDto actor)
    {
        var item = await _repository.GetByIdAsync(id);

        if (item is null)
        {
            return OperationResultDto.Fail("Etkinlik bulunamadı.");
        }

        if (!ReviewWorkflow.CanEdit(item, actor))
        {
            return OperationResultDto.Fail("Bu etkinliği düzenleme yetkin yok. Yayındaki etkinlikleri yalnızca yöneticiler düzenleyebilir.");
        }

        var counts = (await _repository.GetRegistrationCountsAsync(new[] { id })).GetValueOrDefault(id);

        var hasRegistrations = counts.Confirmed + counts.Waitlisted > 0;
        var registrationToggled = (dto.Participation == ParticipationType.None) != (item.Participation == ParticipationType.None);

        if (hasRegistrations && registrationToggled)
        {
            return OperationResultDto.Fail("Kaydı olan bir etkinlikte \"Kayıt gerekmez\" seçeneğine geçilemez (ya da tersi).");
        }



        var wasPending = !item.IsPublished && item.ReviewStatus == ContentReviewStatus.PendingReview;

        var error = await ApplyAsync(item, dto, id, counts.Confirmed)
                    ?? ReviewWorkflow.Apply(item, action, reviewNote, actor);

        if (error is not null)
        {
            return OperationResultDto.Fail(error);
        }

        await _repository.SaveAsync();
        await _reviews.AfterContentSaveAsync(ShareTarget.Event, item.Id, item.Title, item.CreatedByUserId,
            action, reviewNote, actor, wasPending);

        // Kontenjan arttıysa ya da sınırsız olduysa bekleme listesindekiler sırayla onaylanır.
        string? message = null;

        if (item.Participation != ParticipationType.None)
        {
            var capacity = item.Participation == ParticipationType.Registration ? item.Capacity : null;
            var promoted = await _repository.PromoteWaitlistAsync(id, capacity);

            if (promoted.Count > 0)
            {
                var activity = new ActivityInfo(RegistrationTarget.Event, item.Id, item.Title, "/etkinlikler/" + item.Slug, item.StartDate, item.Location);
                await _payments.StartAsync(activity, promoted);
                await _notifications.PromotedAsync(activity, promoted);

                message = $"Bekleme listesinden onaylandı: {string.Join(", ", promoted.Select(p => p.FullName))}.";
            }
        }

        return new OperationResultDto { Succeeded = true, Id = item.Id, Message = message };
    }

    public async Task<OperationResultDto> DeleteAsync(int id, ContentActorDto actor)
    {
        var item = await _repository.GetByIdAsync(id);

        if (item is null)
        {
            return OperationResultDto.Fail("Etkinlik bulunamadı.");
        }

        if (!ReviewWorkflow.CanEdit(item, actor))
        {
            return OperationResultDto.Fail("Bu etkinliği silme yetkin yok.");
        }

        var counts = (await _repository.GetRegistrationCountsAsync(new[] { id })).GetValueOrDefault(id);

        if (counts.Confirmed + counts.Waitlisted > 0)
        {
            return OperationResultDto.Fail("Kaydı olan bir etkinlik silinemez. Kayıtları korumak için yayından kaldırabilirsin.");
        }

        await _repository.DeleteAsync(item);
        return OperationResultDto.Ok();
    }

    public Task<int> CountPendingReviewAsync()
    {
        return _repository.CountPendingReviewAsync();
    }

    private async Task<string?> ApplyAsync(Event e, EventEditDto dto, int? id, int confirmed)
    {
        if (dto.StartDate == default)
        {
            return "Başlangıç tarihi ve saatini seç.";
        }

        if (dto.EndDate is not null && dto.EndDate <= dto.StartDate)
        {
            return "Bitiş saati başlangıçtan sonra olmalı.";
        }

        if (!Enum.IsDefined(dto.Participation))
        {
            return "Geçersiz katılım türü.";
        }

        int? capacity = null;

        if (dto.Participation == ParticipationType.Registration)
        {
            if (dto.Capacity is null or < 1)
            {
                return "Kayıtlı katılımda kontenjan en az 1 olmalı.";
            }

            if (dto.Capacity < confirmed)
            {
                return $"Bu etkinlikte {confirmed} onaylı kayıt var; kontenjan bunun altına düşürülemez.";
            }

            capacity = dto.Capacity;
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

        if (dto.InstallmentCount is not null && (dto.InstallmentCount < 2 || dto.InstallmentCount > 24))
        {
            return "Taksit sayısı 2 ile 24 arasında olmalı (taksit yoksa boş bırak).";
        }

        var ruleError = dto.Participation == ParticipationType.None
            ? null
            : ValidateMinimum(dto.MinParticipants, dto.DecisionHoursBefore, capacity);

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
        await new EnglishSync()
            .Add(e.Title, dto.Title, e.TitleEn, en.Title, v => en.Title = v, v => { dto.Title = TitleText.SingleLine(v); displayTitle = null; })
            .Add(e.Summary, dto.Summary, e.SummaryEn, en.Summary, v => en.Summary = v, v => dto.Summary = v)
            .Add(e.Description, dto.Description, e.DescriptionEn, en.Description, v => en.Description = v, v => dto.Description = v)
            .Add(e.Location, dto.Location, e.LocationEn, en.Location, v => en.Location = v, v => dto.Location = v)
            .ApplyAsync(_translation);

        // Yer Kırmızı Fil'in kendi adresiyse İngilizcesi her zaman Sayfa Metinleri → Etkinlik Yeri'nin İngilizcesi
        var (defaultLocation, defaultLocationEn) = await _siteContent.GetBothAsync(SiteContentKeys.DefaultLocation);

        if (SameText(dto.Location, defaultLocation))
        {
            // Kırmızı Fil'in adresi: Türkçe ve İngilizce her zaman Sayfa Metinleri'ndeki gibi (ad bir satırda, adres altında)
            dto.Location = defaultLocation;
            en.Location = defaultLocationEn;
        }

        e.Title = dto.Title.Trim();
        e.DisplayTitle = displayTitle;
        e.Slug = slug!;
        e.Category = dto.Category.Trim();
        e.Summary = dto.Summary.Trim();
        e.Description = Clean(dto.Description);
        e.StartDate = dto.StartDate;
        e.EndDate = dto.EndDate;
        e.Location = Clean(dto.Location);
        // Fiyatlar küsuratsız (en yakın tam liraya yuvarlanır)
        e.Price = MoneyFormat.Whole(dto.Price);
        e.InstallmentCount = e.Price > 0 ? dto.InstallmentCount : null;

        // Rezervasyon ücreti yalnızca kayıt alınan (kontenjanlı) etkinlikte
        e.DepositAmount = dto.Participation == ParticipationType.Registration && dto.DepositAmount > 0 ? MoneyFormat.Whole(dto.DepositAmount) : null;

        // İngilizce metinler (boşsa sitede Türkçesi görünür)
        e.TitleEn = Clip(en.Title, 150);
        e.SummaryEn = Clip(en.Summary, 300);
        e.DescriptionEn = Clean(en.Description);
        e.LocationEn = Clip(en.Location, 200);
        e.Participation = dto.Participation;
        e.Capacity = capacity;
        CoverImage.Apply(e, dto.ImageUrl, dto.ImageContain, dto.ImageFocus);

        if (dto.Participation == ParticipationType.None)
        {
            ApplyMinimum(e, null, null);
        }
        else
        {
            ApplyMinimum(e, dto.MinParticipants, dto.DecisionHoursBefore);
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
