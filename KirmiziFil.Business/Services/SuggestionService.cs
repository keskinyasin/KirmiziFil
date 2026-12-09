using KirmiziFil.Business.Notifications;
using KirmiziFil.DataAccess.Repositories;
using KirmiziFil.Dto;
using KirmiziFil.Entities;

namespace KirmiziFil.Business.Services;

public class SuggestionService : ISuggestionService
{
    private const int PageSize = 20;

    private readonly ISuggestionRepository _repository;
    private readonly INotificationCenter _center;

    public SuggestionService(ISuggestionRepository repository, INotificationCenter center)
    {
        _repository = repository;
        _center = center;
    }

    public async Task CreateAsync(SuggestionCreateDto dto)
    {
        var suggestion = new Suggestion
        {
            Name = Clean(dto.Name),
            Email = Clean(dto.Email)?.ToLowerInvariant(),
            Topic = dto.Topic,
            Message = dto.Message.Trim(),
            Status = SuggestionStatus.New,
            ConsentGivenAt = DateTime.Now
        };

        await _repository.AddAsync(suggestion);
        await _center.NotifyAsync(NotificationRequests.NewSuggestion(suggestion.Id, suggestion.Name, suggestion.Message));
    }

    public async Task<PagedResultDto<SuggestionDto>> GetPageAsync(SuggestionStatus? status, int page)
    {
        page = Math.Max(1, page);
        var (items, total) = await _repository.GetPageAsync(status, page, PageSize);

        return new PagedResultDto<SuggestionDto>
        {
            Items = items.Select(ToDto).ToList(),
            TotalCount = total,
            Page = page,
            PageSize = PageSize
        };
    }

    public async Task<SuggestionDto?> OpenAsync(int id)
    {
        var suggestion = await _repository.GetByIdAsync(id);

        if (suggestion is null)
        {
            return null;
        }

        if (suggestion.Status == SuggestionStatus.New)
        {
            suggestion.Status = SuggestionStatus.Read;
            await _repository.SaveAsync(suggestion);
        }

        return ToDto(suggestion);
    }

    public async Task<bool> UpdateAsync(int id, SuggestionUpdateDto dto)
    {
        var suggestion = await _repository.GetByIdAsync(id);

        if (suggestion is null || !Enum.IsDefined(dto.Status))
        {
            return false;
        }

        suggestion.Status = dto.Status;
        suggestion.AdminNote = Clean(dto.AdminNote);
        await _repository.SaveAsync(suggestion);
        return true;
    }

    public async Task<IReadOnlyDictionary<SuggestionStatus, int>> CountByStatusAsync()
    {
        return await _repository.CountByStatusAsync();
    }

    private static string? Clean(string? value)
    {
        return string.IsNullOrWhiteSpace(value) ? null : value.Trim();
    }

    private static SuggestionDto ToDto(Suggestion s) => new()
    {
        Id = s.Id,
        Name = s.Name,
        Email = s.Email,
        Topic = s.Topic,
        Message = s.Message,
        Status = s.Status,
        AdminNote = s.AdminNote,
        CreatedAt = s.CreatedAt,
        UpdatedAt = s.UpdatedAt
    };
}
