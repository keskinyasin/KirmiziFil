using System.Text.RegularExpressions;
using KirmiziFil.Business.Analytics;
using KirmiziFil.DataAccess.Repositories;
using KirmiziFil.Dto;
using KirmiziFil.Entities;

namespace KirmiziFil.Business.Services;

public partial class AnalyticsService : IAnalyticsService
{
    private const string BlogPrefix = "/blog/";

    private static readonly Dictionary<string, string> PageNames = new()
    {
        ["/"] = "Ana Sayfa",
        ["/blog"] = "Blog",
        ["/workshop"] = "Atölyeler (eski adres)",
        ["/etkinlikler"] = "Etkinlikler",
        ["/repair"] = "Tamir (eski adres)",
        ["/tamir"] = "Tamir",
        ["/atolyeler"] = "Atölyeler",
        ["/oneriler"] = "Dilek ve Öneriler"
    };

    private static readonly Dictionary<string, string> DeviceNames = new()
    {
        [nameof(DeviceType.Desktop)] = "Masaüstü",
        [nameof(DeviceType.Mobile)] = "Mobil",
        [nameof(DeviceType.Tablet)] = "Tablet"
    };

    [GeneratedRegex("^[a-z0-9-]{1,60}$")]
    private static partial Regex ClickNamePattern();

    private readonly IAnalyticsRepository _repository;
    private readonly VisitorHasher _hasher;

    public AnalyticsService(IAnalyticsRepository repository, VisitorHasher hasher)
    {
        _repository = repository;
        _hasher = hasher;
    }

    public async Task TrackPageViewAsync(PageViewTrackDto dto)
    {
        var path = TrafficClassifier.NormalizePath(dto.Path);

        if (path is null || TrafficClassifier.IsBot(dto.UserAgent))
        {
            return;
        }

        await _repository.AddPageViewAsync(new PageView
        {
            Path = path,
            VisitorHash = _hasher.Hash(dto.IpAddress, dto.UserAgent),
            Device = TrafficClassifier.DetectDevice(dto.UserAgent),
            Source = TrafficClassifier.DetectSource(dto.Referrer, dto.Host, dto.UtmSource)
        });
    }

    public async Task TrackClickAsync(ClickTrackDto dto)
    {
        var path = TrafficClassifier.NormalizePath(dto.Path);

        if (path is null
            || string.IsNullOrEmpty(dto.Name)
            || !ClickNamePattern().IsMatch(dto.Name)
            || TrafficClassifier.IsBot(dto.UserAgent))
        {
            return;
        }

        await _repository.AddClickAsync(new ClickEvent
        {
            Name = dto.Name,
            Path = path,
            VisitorHash = _hasher.Hash(dto.IpAddress, dto.UserAgent)
        });
    }

    public async Task<AnalyticsReportDto> GetReportAsync(int days)
    {
        days = Math.Clamp(days, 1, 366);
        var from = DateTime.Today.AddDays(-(days - 1));

        var daily = await _repository.GetDailyTrafficAsync(from);
        var totals = await _repository.GetTotalsAsync(from);
        var pages = await _repository.GetTopPagesAsync(from, 15);
        var posts = await _repository.GetPagesByPrefixAsync(from, BlogPrefix, 500);
        var sources = await _repository.GetSourcesAsync(from);
        var devices = await _repository.GetDevicesAsync(from);
        var clicks = await _repository.GetClicksAsync(from);
        var site = await _repository.GetSiteTotalsAsync(from);

        var slugs = pages.Select(p => p.Key).Concat(posts.Select(p => p.Key))
            .Where(p => p.StartsWith(BlogPrefix))
            .Select(p => p[BlogPrefix.Length..])
            .Distinct()
            .ToList();
        var titles = await _repository.GetBlogTitlesAsync(slugs);

        var byDate = daily.ToDictionary(d => d.Date.Date);

        return new AnalyticsReportDto
        {
            Days = days,
            From = from,
            PageViews = totals.PageViews,
            Visitors = totals.Visitors,
            BlogReads = posts.Sum(p => p.Visitors),
            Clicks = clicks.Sum(c => c.Count),

            Daily = Enumerable.Range(0, days)
                .Select(i => from.AddDays(i))
                .Select(date => byDate.TryGetValue(date, out var row)
                    ? new DailyTrafficDto { Date = date, PageViews = row.PageViews, Visitors = row.Visitors }
                    : new DailyTrafficDto { Date = date })
                .ToList(),

            TopPages = pages
                .Select(p => new RankedItemDto { Label = PageLabel(p.Key, titles), Detail = p.Key, Count = p.Count, Visitors = p.Visitors })
                .ToList(),

            TopPosts = posts
                .Take(10)
                .Select(p => new RankedItemDto { Label = PageLabel(p.Key, titles), Detail = p.Key, Count = p.Count, Visitors = p.Visitors })
                .ToList(),

            // Site içi geçişler kaynak değildir; yalnızca siteye nereden gelindiği gösterilir.
            Sources = sources
                .Where(s => s.Key != TrafficClassifier.InternalSource)
                .Select(s => new RankedItemDto { Label = s.Key, Count = s.Count, Visitors = s.Visitors })
                .ToList(),

            Devices = devices
                .Select(d => new RankedItemDto { Label = DeviceNames.GetValueOrDefault(d.Key, d.Key), Count = d.Count, Visitors = d.Visitors })
                .ToList(),

            ClickItems = clicks
                .Select(c => new RankedItemDto { Label = TrackedClicks.LabelFor(c.Key), Detail = c.Key, Count = c.Count, Visitors = c.Visitors })
                .ToList(),

            Totals = new SiteTotalsDto
            {
                NewsletterTotal = site.NewsletterTotal,
                NewsletterNew = site.NewsletterNew,
                WorkshopConfirmed = site.WorkshopConfirmed,
                WorkshopWaitlisted = site.WorkshopWaitlisted,
                EventConfirmed = site.EventConfirmed,
                EventWaitlisted = site.EventWaitlisted,
                RepairRequests = site.RepairRequests
            }
        };
    }

    private static string PageLabel(string path, IReadOnlyDictionary<string, string> blogTitles)
    {
        if (PageNames.TryGetValue(path, out var name))
        {
            return name;
        }

        if (path.StartsWith(BlogPrefix) && blogTitles.TryGetValue(path[BlogPrefix.Length..], out var title))
        {
            return title;
        }

        return path;
    }
}
