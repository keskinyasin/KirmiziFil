using KirmiziFil.Dto;

namespace KirmiziFil.Business.Services;

public interface IBlogService
{
    Task<IReadOnlyList<BlogPostDto>> GetLatestPostsAsync(int count, string? category = null);

    Task<PagedResultDto<BlogPostDto>> SearchAsync(BlogSearchRequestDto request);

    Task<BlogPostDetailDto?> GetBySlugAsync(string slug);

    /// <summary>Aynı kategoriden yazılar; yetmezse en yeni yazılarla tamamlanır.</summary>
    Task<IReadOnlyList<BlogPostDto>> GetRelatedAsync(BlogPostDto post, int count);

    Task<IReadOnlyList<string>> GetCategoriesAsync();

    Task<IReadOnlyList<BlogArchiveMonthDto>> GetArchiveAsync();
}
