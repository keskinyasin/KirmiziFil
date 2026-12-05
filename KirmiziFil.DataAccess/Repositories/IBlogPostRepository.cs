using KirmiziFil.Entities;

namespace KirmiziFil.DataAccess.Repositories;

public interface IBlogPostRepository
{
    Task<IReadOnlyList<BlogPost>> GetLatestAsync(int count, string? category = null);

    /// <summary>Arama, kategori ve ay filtresine uyan yazıların bir sayfası ve toplam sayısı.</summary>
    Task<(IReadOnlyList<BlogPost> Items, int TotalCount)> SearchAsync(
        string? search, string? category, int? year, int? month, int skip, int take);

    Task<BlogPost?> GetBySlugAsync(string slug);

    /// <summary>Aynı kategoriden, verilen yazı dışındaki en yeni yazılar.</summary>
    Task<IReadOnlyList<BlogPost>> GetRelatedAsync(int excludeId, string category, int count);

    Task<IReadOnlyList<string>> GetCategoriesAsync();

    /// <summary>Yayınlanmış yazıların ay bazında sayısı (yeniden eskiye).</summary>
    Task<IReadOnlyList<(int Year, int Month, int Count)>> GetArchiveAsync();
}
