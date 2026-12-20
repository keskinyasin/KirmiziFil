using KirmiziFil.Business.Localization;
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
            Title = ContentLang.Pick(entity.Title, entity.TitleEn),
            DisplayTitle = ContentLang.Pick(entity.DisplayTitle ?? entity.Title, entity.TitleEn),
            Slug = entity.Slug,
            Category = entity.Category,
            Summary = ContentLang.Pick(entity.Summary, entity.SummaryEn),
            Description = ContentLang.PickOptional(entity.Description, entity.DescriptionEn),
            StartDate = entity.StartDate,
            EndDate = entity.EndDate,
            Location = ContentLang.PickOptional(entity.Location, entity.LocationEn),
            IsTurkishOnly = ContentLang.IsMissing(entity.TitleEn),
            Price = entity.Price,
            DepositAmount = entity.DepositAmount,
            InstallmentCount = entity.InstallmentCount,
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
            Title = ContentLang.Pick(entity.Title, entity.TitleEn),
            DisplayTitle = ContentLang.Pick(entity.DisplayTitle ?? entity.Title, entity.TitleEn),
            Slug = entity.Slug,
            Summary = ContentLang.Pick(entity.Summary, entity.SummaryEn),
            Description = ContentLang.Pick(entity.Description, entity.DescriptionEn),
            Instructor = entity.Instructor,
            Location = ContentLang.PickOptional(entity.Location, entity.LocationEn),
            IsTurkishOnly = ContentLang.IsMissing(entity.TitleEn),
            Price = entity.Price,
            DepositAmount = entity.DepositAmount,
            Capacity = entity.Capacity,
            ImageUrl = entity.ImageUrl,
            ImageContain = entity.ImageContain,
            ImageFocus = entity.ImageFocus,
            Sessions = entity.Sessions
                .OrderBy(s => s.StartDate)
                .Select(s => new WorkshopSessionDto { Id = s.Id, StartDate = s.StartDate, EndDate = s.EndDate, Topic = ContentLang.PickOptional(s.Topic, s.TopicEn) })
                .ToList(),
            ConfirmedCount = confirmedCount,
            IsRegistrationOpen = isRegistrationOpen,
            IsCancelled = entity.CancelledAt is not null,
            Kind = entity.Kind,
            Level = entity.Level,
            AgeGroup = ContentLang.PickOptional(entity.AgeGroup, entity.AgeGroupEn),
            Prerequisites = ContentLang.PickOptional(entity.Prerequisites, entity.PrerequisitesEn),
            InstallmentCount = entity.InstallmentCount,
            PricingNote = ContentLang.PickOptional(entity.PricingNote, entity.PricingNoteEn)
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
        dto.Title = ContentLang.Pick(entity.Title, entity.TitleEn);
        dto.DisplayTitle = ContentLang.Pick(entity.DisplayTitle ?? entity.Title, entity.TitleEn);
        dto.Slug = entity.Slug;
        dto.Summary = ContentLang.Pick(entity.Summary, entity.SummaryEn);
        dto.IsTurkishOnly = ContentLang.IsMissing(entity.TitleEn);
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
