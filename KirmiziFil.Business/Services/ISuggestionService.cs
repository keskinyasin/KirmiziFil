using KirmiziFil.Dto;
using KirmiziFil.Entities;

namespace KirmiziFil.Business.Services;

public interface ISuggestionService
{
    Task CreateAsync(SuggestionCreateDto dto);

    Task<PagedResultDto<SuggestionDto>> GetPageAsync(SuggestionStatus? status, int page);

    /// <summary>Mesajı getirir; "Yeni" ise "Okundu" yapar.</summary>
    Task<SuggestionDto?> OpenAsync(int id);

    Task<bool> UpdateAsync(int id, SuggestionUpdateDto dto);

    Task<IReadOnlyDictionary<SuggestionStatus, int>> CountByStatusAsync();
}
