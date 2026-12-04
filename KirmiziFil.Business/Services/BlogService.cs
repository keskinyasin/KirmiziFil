using KirmiziFil.Business.Mapping;
using KirmiziFil.DataAccess.Repositories;
using KirmiziFil.Dto;

namespace KirmiziFil.Business.Services;

public class BlogService : IBlogService
{
    private readonly IBlogPostRepository _blogPostRepository;

    public BlogService(IBlogPostRepository blogPostRepository)
    {
        _blogPostRepository = blogPostRepository;
    }

    public async Task<IReadOnlyList<BlogPostDto>> GetLatestPostsAsync(int count, string? category = null)
    {
        var posts = await _blogPostRepository.GetLatestAsync(count, category);

        return posts.Select(p => p.ToDto()).ToList();
    }
}
