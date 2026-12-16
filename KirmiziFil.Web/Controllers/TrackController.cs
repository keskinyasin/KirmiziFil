using System.Text.Json;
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
    private const int MaxBodyLength = 4096;

    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    private readonly IAnalyticsService _analytics;

    public TrackController(IAnalyticsService analytics)
    {
        _analytics = analytics;
    }

    [HttpPost("pv")]
    public async Task<IActionResult> PageView()
    {
        var request = await ReadBodyAsync<PageViewRequest>();

        if (request is null || ShouldIgnore() || IsPrivatePath(request.Path))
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
    public async Task<IActionResult> Click()
    {
        var request = await ReadBodyAsync<ClickRequest>();

        if (request is null || ShouldIgnore() || IsPrivatePath(request.Path))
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

    /// <summary>
    /// Gövdeyi içerik türünden bağımsız JSON olarak okur (sendBeacon text/plain gönderir).
    /// </summary>
    private async Task<T?> ReadBodyAsync<T>() where T : class
    {
        if (Request.ContentLength > MaxBodyLength)
        {
            return null;
        }

        using var reader = new StreamReader(Request.Body);
        var body = await reader.ReadToEndAsync();

        if (body.Length == 0 || body.Length > MaxBodyLength)
        {
            return null;
        }

        try
        {
            return JsonSerializer.Deserialize<T>(body, JsonOptions);
        }
        catch (JsonException)
        {
            return null;
        }
    }

    private bool ShouldIgnore()
    {
        // Yönetim paneli kullanıcıları siteyi gezerken istatistikleri şişirmesin.
        return User.Identity?.IsAuthenticated == true;
    }

    /// <summary>Adresinde gizli anahtar olan sayfalar (düzenleyen bağlantısı) istatistiğe yazılmaz.</summary>
    private static bool IsPrivatePath(string? path) =>
        path is not null && path.StartsWith("/duzenleyen", StringComparison.OrdinalIgnoreCase);

    public sealed record PageViewRequest(string? Path, string? Referrer, string? Utm);

    public sealed record ClickRequest(string? Name, string? Path);
}
