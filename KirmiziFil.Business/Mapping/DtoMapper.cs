using KirmiziFil.Dto;
using KirmiziFil.Entities;

namespace KirmiziFil.Business.Mapping;

/// <summary>Entity → DTO dönüşümleri. Web katmanı entity görmez.</summary>
public static class DtoMapper
{
    public static EventDto ToDto(this Event entity, int confirmedCount, bool isRegistrationOpen)
    {
        return new EventDto
        {
            Id = entity.Id,
            Title = entity.Title,
            Slug = entity.Slug,
            Category = entity.Category,
            Summary = entity.Summary,
            Description = entity.Description,
            StartDate = entity.StartDate,
            EndDate = entity.EndDate,
            Location = entity.Location,
            Price = entity.Price,
            Participation = entity.Participation,
            Capacity = entity.Capacity,
            ImageUrl = entity.ImageUrl,
            ImageContain = entity.ImageContain,
            ImageFocus = entity.ImageFocus,
            ConfirmedCount = confirmedCount,
            IsRegistrationOpen = isRegistrationOpen,
            IsCancelled = entity.CancelledAt is not null
        };
    }

    public static WorkshopDto ToDto(this Workshop entity, int confirmedCount, bool isRegistrationOpen)
    {
        return new WorkshopDto
        {
            Id = entity.Id,
            Title = entity.Title,
            Slug = entity.Slug,
            Summary = entity.Summary,
            Description = entity.Description,
            Instructor = entity.Instructor,
            Location = entity.Location,
            Price = entity.Price,
            Capacity = entity.Capacity,
            ImageUrl = entity.ImageUrl,
            ImageContain = entity.ImageContain,
            ImageFocus = entity.ImageFocus,
            Sessions = entity.Sessions
                .OrderBy(s => s.StartDate)
                .Select(s => new WorkshopSessionDto { Id = s.Id, StartDate = s.StartDate, EndDate = s.EndDate, Topic = s.Topic })
                .ToList(),
            ConfirmedCount = confirmedCount,
            IsRegistrationOpen = isRegistrationOpen,
            IsCancelled = entity.CancelledAt is not null,
            Kind = entity.Kind,
            Level = entity.Level,
            AgeGroup = entity.AgeGroup,
            Prerequisites = entity.Prerequisites,
            InstallmentCount = entity.InstallmentCount,
            PricingNote = entity.PricingNote
        };
    }

    public static BlogPostDto ToDto(this BlogPost entity)
    {
        return Fill(entity, new BlogPostDto());
    }

    public static BlogPostDetailDto ToDetailDto(this BlogPost entity, string contentHtml, int readingMinutes)
    {
        var dto = Fill(entity, new BlogPostDetailDto());
        dto.ContentHtml = contentHtml;
        dto.ReadingMinutes = readingMinutes;
        return dto;
    }

    private static T Fill<T>(BlogPost entity, T dto) where T : BlogPostDto
    {
        dto.Id = entity.Id;
        dto.Title = entity.Title;
        dto.Slug = entity.Slug;
        dto.Summary = entity.Summary;
        dto.Category = entity.Category;
        dto.Author = entity.Author;
        dto.ImageUrl = entity.ImageUrl;
        dto.ImageContain = entity.ImageContain;
        dto.ImageFocus = entity.ImageFocus;
        dto.PublishedAt = entity.PublishedAt;
        dto.CreatedAt = entity.CreatedAt;
        return dto;
    }
}
