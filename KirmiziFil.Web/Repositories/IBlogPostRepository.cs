using KirmiziFil.Web.Entities;

namespace KirmiziFil.Web.Repositories;

public interface IBlogPostRepository
{
    Task<IReadOnlyList<BlogPost>> GetLatestAsync(int count, string? category = null);
}
