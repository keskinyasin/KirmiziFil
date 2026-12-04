using KirmiziFil.Web.Entities;
using KirmiziFil.Web.Repositories;

namespace KirmiziFil.Web.Services;

public class BlogService : IBlogService
{
    private readonly IBlogPostRepository _blogPostRepository;

    public BlogService(IBlogPostRepository blogPostRepository)
    {
        _blogPostRepository = blogPostRepository;
    }

    public Task<IReadOnlyList<BlogPost>> GetLatestPostsAsync(int count, string? category = null)
    {
        return _blogPostRepository.GetLatestAsync(count, category);
    }
}
