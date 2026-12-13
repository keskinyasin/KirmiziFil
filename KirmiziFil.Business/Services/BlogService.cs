using System.Net;
using System.Text.RegularExpressions;
using KirmiziFil.Business.Content;
using KirmiziFil.Business.Mapping;
using KirmiziFil.DataAccess.Repositories;
using KirmiziFil.Dto;

namespace KirmiziFil.Business.Services;

public partial class BlogService : IBlogService
{
    private const int MaxPageSize = 30;
    private const int WordsPerMinute = 200;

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

    public async Task<PagedResultDto<BlogPostDto>> SearchAsync(BlogSearchRequestDto request)
    {
        var pageSize = Math.Clamp(request.PageSize, 1, MaxPageSize);
        var page = Math.Max(1, request.Page);

        // Ay filtresi yalnızca yıl ve ay birlikte geçerliyse uygulanır
        int? year = request.Year is >= 2000 and <= 2100 ? request.Year : null;
        int? month = request.Month is >= 1 and <= 12 ? request.Month : null;

        if (year is null || month is null)
        {
            year = null;
            month = null;
        }

        var (items, total) = await _blogPostRepository.SearchAsync(
            request.Search, request.Category, year, month, (page - 1) * pageSize, pageSize);

        return new PagedResultDto<BlogPostDto>
        {
            Items = items.Select(p => p.ToDto()).ToList(),
            TotalCount = total,
            Page = page,
            PageSize = pageSize
        };
    }

    public async Task<BlogPostDetailDto?> GetBySlugAsync(string slug)
    {
        var post = await _blogPostRepository.GetBySlugAsync(slug);

        if (post is null)
        {
            return null;
        }

        var html = BlogContentSanitizer.Sanitize(KirmiziFil.Business.Localization.ContentLang.Pick(post.Content, post.ContentEn));
        var dto = post.ToDetailDto(html, CalculateReadingMinutes(html));

        return dto;
    }

    public async Task<IReadOnlyList<BlogPostDto>> GetRelatedAsync(BlogPostDto post, int count)
    {
        var related = (await _blogPostRepository.GetRelatedAsync(post.Id, post.Category, count)).ToList();

        if (related.Count < count)
        {
            var latest = await _blogPostRepository.GetLatestAsync(count + 1);
            related.AddRange(latest
                .Where(p => p.Id != post.Id && related.All(r => r.Id != p.Id))
                .Take(count - related.Count));
        }

        return related.Select(p => p.ToDto()).ToList();
    }

    public Task<IReadOnlyList<string>> GetCategoriesAsync()
    {
        return _blogPostRepository.GetCategoriesAsync();
    }

    public async Task<IReadOnlyList<BlogArchiveMonthDto>> GetArchiveAsync()
    {
        var months = await _blogPostRepository.GetArchiveAsync();

        return months
            .Select(m => new BlogArchiveMonthDto { Year = m.Year, Month = m.Month, Count = m.Count })
            .ToList();
    }

    private static int CalculateReadingMinutes(string html)
    {
        var text = WebUtility.HtmlDecode(TagRegex().Replace(html, " "));
        var words = text.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries).Length;

        return Math.Max(1, (int)Math.Round(words / (double)WordsPerMinute));
    }

    [GeneratedRegex("<[^>]+>")]
    private static partial Regex TagRegex();
}
