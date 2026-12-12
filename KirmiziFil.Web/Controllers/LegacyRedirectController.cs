using Microsoft.AspNetCore.Mvc;

namespace KirmiziFil.Web.Controllers;

/// <summary>
/// Eski İngilizce adresleri yeni Türkçe adreslere kalıcı olarak (301) yönlendirir:
/// /Repair → /tamir, /Workshop → /atolyeler, /workshop/x → /atolyeler/x, /admin/repair/… → /admin/tamir/…
/// Paylaşılmış bağlantılar ve basılı QR kodları çalışmaya devam eder; Google yeni adresi öğrenir.
/// </summary>
[ApiExplorerSettings(IgnoreApi = true)]
public class LegacyRedirectController : Controller
{
    [HttpGet("repair")]
    [HttpGet("repair/index")]
    public IActionResult Repair() => Moved("/tamir");

    [HttpGet("workshop")]
    [HttpGet("workshop/index")]
    public IActionResult Workshops() => Moved("/atolyeler");

    [HttpGet("workshop/{slug}")]
    public IActionResult Workshop(string slug) => Moved("/atolyeler/" + Uri.EscapeDataString(slug));

    [HttpGet("admin/repair/{**rest}")]
    public IActionResult AdminRepair(string? rest) => Moved("/admin/tamir" + (string.IsNullOrEmpty(rest) ? "" : "/" + rest));

    private IActionResult Moved(string path) => RedirectPermanent(path + Request.QueryString);
}
