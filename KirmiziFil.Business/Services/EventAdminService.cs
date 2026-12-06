using KirmiziFil.Business.Content;
using KirmiziFil.DataAccess.Repositories;
using KirmiziFil.Dto;
using KirmiziFil.Entities;

namespace KirmiziFil.Business.Services;

public class EventAdminService : IEventAdminService
{
    private readonly IEventRepository _repository;

    public EventAdminService(IEventRepository repository)
    {
        _repository = repository;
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
                Slug = e.Slug,
                Category = e.Category,
                ImageUrl = e.ImageUrl,
                State = ReviewWorkflow.StateOf(e),
                StartDate = e.StartDate,
                Participation = e.Participation,
                Capacity = e.Capacity,
                Confirmed = c.Confirmed,
                Waitlisted = c.Waitlisted,
                CanEdit = ReviewWorkflow.CanEdit(e, actor)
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
                Title = e.Title,
                Slug = e.Slug,
                Category = e.Category,
                Summary = e.Summary,
                Description = e.Description,
                StartDate = e.StartDate,
                EndDate = e.EndDate,
                Location = e.Location,
                Price = e.Price,
                Participation = e.Participation,
                Capacity = e.Capacity,
                ImageUrl = e.ImageUrl,
                ImageContain = e.ImageContain,
                ImageFocus = e.ImageFocus
            }
        };
    }

    public async Task<IReadOnlyList<string>> GetCategoriesAsync()
    {
        var categories = await _repository.GetAllCategoriesAsync();

        // "Repair" ve "Kafe" sitede özel sayfalarda listelendiği için hep önerilsin.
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

        if (counts.Waitlisted > 0 && dto.Participation == ParticipationType.Rsvp)
        {
            return OperationResultDto.Fail($"Bekleme listesinde {counts.Waitlisted} kişi var; sınırsıza geçmeden önce kayıt listesinden onları onaylamalısın.");
        }

        var error = await ApplyAsync(item, dto, id, counts.Confirmed)
                    ?? ReviewWorkflow.Apply(item, action, reviewNote, actor);

        if (error is not null)
        {
            return OperationResultDto.Fail(error);
        }

        await _repository.SaveAsync();
        return OperationResultDto.Ok(item.Id);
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

        var (slug, slugError) = await ReviewWorkflow.ResolveSlugAsync(
            dto.Slug, dto.Title, candidate => _repository.SlugExistsAsync(candidate, id));

        if (slugError is not null)
        {
            return slugError;
        }

        e.Title = dto.Title.Trim();
        e.Slug = slug!;
        e.Category = dto.Category.Trim();
        e.Summary = dto.Summary.Trim();
        e.Description = Clean(dto.Description);
        e.StartDate = dto.StartDate;
        e.EndDate = dto.EndDate;
        e.Location = Clean(dto.Location);
        e.Price = dto.Price;
        e.Participation = dto.Participation;
        e.Capacity = capacity;
        CoverImage.Apply(e, dto.ImageUrl, dto.ImageContain, dto.ImageFocus);

        return null;
    }

    private static string? Clean(string? value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim();
}
