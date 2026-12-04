using KirmiziFil.Entities;

namespace KirmiziFil.DataAccess.Repositories;

public interface IBlogPostRepository
{
    Task<IReadOnlyList<BlogPost>> GetLatestAsync(int count, string? category = null);
}
