using KirmiziFil.Entities;

namespace KirmiziFil.DataAccess.Repositories;

public interface IAnalyticsRepository
{
    Task AddPageViewAsync(PageView pageView);

    Task AddClickAsync(ClickEvent click);

    /// <summary>Gün gün görüntüleme ve tekil ziyaretçi sayısı.</summary>
    Task<List<DailyTrafficRow>> GetDailyTrafficAsync(DateTime from);

    /// <summary>Dönemdeki toplam görüntüleme ve tekil ziyaretçi (ziyaretçi özeti günlük olduğu için gün başına tekil).</summary>
    Task<(int PageViews, int Visitors)> GetTotalsAsync(DateTime from);

    Task<List<CountRow>> GetTopPagesAsync(DateTime from, int take);

    /// <summary>Yolu verilen önekle başlayan sayfalar (örn. "/blog/").</summary>
    Task<List<CountRow>> GetPagesByPrefixAsync(DateTime from, string prefix, int take);

    Task<List<CountRow>> GetSourcesAsync(DateTime from);

    Task<List<CountRow>> GetDevicesAsync(DateTime from);

    Task<List<CountRow>> GetClicksAsync(DateTime from);

    Task<SiteTotalsRow> GetSiteTotalsAsync(DateTime from);

    /// <summary>Slug → başlık (yayında olsun olmasın).</summary>
    Task<Dictionary<string, string>> GetBlogTitlesAsync(IReadOnlyCollection<string> slugs);
}
