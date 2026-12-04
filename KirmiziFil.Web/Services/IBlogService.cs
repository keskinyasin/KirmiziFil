using KirmiziFil.Web.Entities;

namespace KirmiziFil.Web.Services;

public interface IBlogService
{
    Task<IReadOnlyList<BlogPost>> GetLatestPostsAsync(int count, string? category = null);
}
