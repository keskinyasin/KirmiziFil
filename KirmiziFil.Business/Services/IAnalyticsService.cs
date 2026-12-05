using KirmiziFil.Dto;

namespace KirmiziFil.Business.Services;

public interface IAnalyticsService
{
    Task TrackPageViewAsync(PageViewTrackDto dto);

    Task TrackClickAsync(ClickTrackDto dto);

    /// <summary>Son <paramref name="days"/> günün raporu (bugün dahil).</summary>
    Task<AnalyticsReportDto> GetReportAsync(int days);
}
