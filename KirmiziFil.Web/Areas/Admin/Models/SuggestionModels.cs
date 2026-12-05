using KirmiziFil.Dto;
using KirmiziFil.Entities;

namespace KirmiziFil.Web.Areas.Admin.Models;

public class SuggestionListViewModel
{
    /// <summary>null: arşiv dışındakilerin hepsi.</summary>
    public SuggestionStatus? Status { get; set; }

    public PagedResultDto<SuggestionDto> Result { get; set; } = new();

    public IReadOnlyDictionary<SuggestionStatus, int> Counts { get; set; } = new Dictionary<SuggestionStatus, int>();

    public int CountOf(SuggestionStatus status) => Counts.GetValueOrDefault(status);

    public int ActiveCount => Counts.Where(c => c.Key != SuggestionStatus.Archived).Sum(c => c.Value);
}

public class SuggestionDetailViewModel
{
    public SuggestionDto Suggestion { get; set; } = new();

    public SuggestionStatus Status { get; set; }

    public string? AdminNote { get; set; }
}
