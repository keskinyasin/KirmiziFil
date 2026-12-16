using KirmiziFil.Entities;

namespace KirmiziFil.DataAccess.Repositories;

public sealed record SearchWorkshopRow(int Id, WorkshopKind Kind, string Title, string Slug, string Summary, string Description,
    string? Instructor, string? Location, string? ImageUrl, DateTime? FirstStart, DateTime? LastEnd, bool IsCancelled,
    string? TitleEn = null, string? SummaryEn = null, string? DescriptionEn = null, string? LocationEn = null);

public sealed record SearchEventRow(int Id, string Title, string Slug, string Category, string Summary, string? Description,
    string? Location, string? ImageUrl, DateTime Start, DateTime? End, bool IsCancelled,
    string? TitleEn = null, string? SummaryEn = null, string? DescriptionEn = null, string? LocationEn = null);

public sealed record SearchPostRow(string Title, string Slug, string Summary, string Content, string Category, string Author,
    string? ImageUrl, DateTime PublishedAt, string? TitleEn = null, string? SummaryEn = null, string? ContentEn = null);

public sealed record SearchMenuRow(int CategoryId, string CategoryName, string Name, string? Description, string? Ingredients,
    decimal? Price, bool IsAvailable, string? CategoryNameEn = null, string? NameEn = null, string? DescriptionEn = null, string? IngredientsEn = null);

public sealed record SearchSecondHandRow(int Id, string Title, string? TitleEn, string? Description, string? DescriptionEn,
    string Category, string? Size, decimal? Price, SecondHandStatus Status, string? ImageUrl);

public sealed record SearchTermRow(string Term, int Count, int NoResultCount);

/// <summary>Site içi arama: yalnızca yayındaki içerikler ve arama kayıtları.</summary>
public interface ISearchRepository
{
    Task<List<SearchWorkshopRow>> GetWorkshopsAsync();

    Task<List<SearchEventRow>> GetEventsAsync();

    Task<List<SearchPostRow>> GetPostsAsync(DateTime now);

    Task<List<SearchMenuRow>> GetMenuAsync();

    /// <summary>Vitrinde satışta ya da ayırtılmış ikinci el ürünler.</summary>
    Task<List<SearchSecondHandRow>> GetSecondHandAsync();

    void Add(SearchLog log);

    Task SaveAsync();

    /// <summary>[from, …) aralığındaki aramalar, terime göre toplanmış.</summary>
    Task<List<SearchTermRow>> GetTermsAsync(DateTime from);
}
