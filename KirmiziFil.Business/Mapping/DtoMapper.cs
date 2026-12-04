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
            ConfirmedCount = confirmedCount,
            IsRegistrationOpen = isRegistrationOpen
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
            Sessions = entity.Sessions
                .OrderBy(s => s.StartDate)
                .Select(s => new WorkshopSessionDto { StartDate = s.StartDate, EndDate = s.EndDate })
                .ToList(),
            ConfirmedCount = confirmedCount,
            IsRegistrationOpen = isRegistrationOpen
        };
    }

    public static BlogPostDto ToDto(this BlogPost entity)
    {
        return new BlogPostDto
        {
            Id = entity.Id,
            Title = entity.Title,
            Slug = entity.Slug,
            Summary = entity.Summary,
            Category = entity.Category,
            Author = entity.Author,
            ImageUrl = entity.ImageUrl,
            PublishedAt = entity.PublishedAt,
            CreatedAt = entity.CreatedAt
        };
    }
}
