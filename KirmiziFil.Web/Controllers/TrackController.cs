using KirmiziFil.Business.Services;
using KirmiziFil.Dto;
using Microsoft.AspNetCore.Mvc;

namespace KirmiziFil.Web.Controllers;

/// <summary>
/// wwwroot/js/analytics.js'in gönderdiği sayfa görüntüleme ve tıklama bildirimleri.
/// Çerez kullanılmaz; panele giriş yapmış kullanıcıların gezintisi sayılmaz.
/// </summary>
[Route("t")]
[IgnoreAntiforgeryToken]
public class TrackController : Controller
{
    private readonly IAnalyticsService _analytics;

    public TrackController(IAnalyticsService analytics)
    {
        _analytics = analytics;
    }

    [HttpPost("pv")]
    public async Task<IActionResult> PageView([FromBody] PageViewRequest request)
    {
        if (ShouldIgnore())
        {
            return NoContent();
        }

        await _analytics.TrackPageViewAsync(new PageViewTrackDto
        {
            Path = request.Path,
            Referrer = request.Referrer,
            UtmSource = request.Utm,
            UserAgent = Request.Headers.UserAgent.ToString(),
            IpAddress = HttpContext.Connection.RemoteIpAddress?.ToString(),
            Host = Request.Host.Host
        });

        return NoContent();
    }

    [HttpPost("c")]
    public async Task<IActionResult> Click([FromBody] ClickRequest request)
    {
        if (ShouldIgnore())
        {
            return NoContent();
        }

        await _analytics.TrackClickAsync(new ClickTrackDto
        {
            Name = request.Name,
            Path = request.Path,
            UserAgent = Request.Headers.UserAgent.ToString(),
            IpAddress = HttpContext.Connection.RemoteIpAddress?.ToString()
        });

        return NoContent();
    }

    private bool ShouldIgnore()
    {
        // Yönetim paneli kullanıcıları siteyi gezerken istatistikleri şişirmesin.
        return User.Identity?.IsAuthenticated == true;
    }

    public sealed record PageViewRequest(string? Path, string? Referrer, string? Utm);

    public sealed record ClickRequest(string? Name, string? Path);
}
