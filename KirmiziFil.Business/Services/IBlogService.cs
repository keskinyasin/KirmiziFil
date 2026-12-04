using KirmiziFil.Dto;

namespace KirmiziFil.Business.Services;

public interface IBlogService
{
    Task<IReadOnlyList<BlogPostDto>> GetLatestPostsAsync(int count, string? category = null);
}
