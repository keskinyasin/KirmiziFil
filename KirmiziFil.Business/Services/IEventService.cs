using KirmiziFil.Dto;

namespace KirmiziFil.Business.Services;

public interface IEventService
{
    Task<IReadOnlyList<EventDto>> GetUpcomingEventsAsync(int count, string? category = null);

    Task<EventDto?> GetBySlugAsync(string slug);

    Task<RegistrationResult> RegisterAsync(string slug, RegistrationRequestDto request);
}
