using KirmiziFil.Entities;

namespace KirmiziFil.DataAccess.Repositories;

public interface ISuggestionRepository
{
    Task AddAsync(Suggestion suggestion);

    /// <summary>En yeni önce. status null ise arşiv dışındakilerin hepsi.</summary>
    Task<(List<Suggestion> Items, int TotalCount)> GetPageAsync(SuggestionStatus? status, int page, int pageSize);

    Task<Suggestion?> GetByIdAsync(int id);

    Task SaveAsync(Suggestion suggestion);

    Task<Dictionary<SuggestionStatus, int>> CountByStatusAsync();
}
