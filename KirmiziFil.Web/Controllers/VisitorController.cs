using KirmiziFil.Web.Localization;
using System.ComponentModel.DataAnnotations;
using KirmiziFil.Business.Visitors;
using KirmiziFil.Dto;
using KirmiziFil.Web.ViewModels;
using Microsoft.AspNetCore.Mvc;

namespace KirmiziFil.Web.Controllers;

/// <summary>
/// Ziyaretçi tarafı: "Kayıtlarım" (e-postayla gelen bağlantı ya da 6 haneli kodla giriş, kayıtları görme ve iptal)
/// ve hatırlatma bildirimleri için cihaz aboneliği. Ziyaretçinin hesabı yoktur; doğrulanan e-posta imzalı bir çerezde durur.
/// </summary>
public class VisitorController : Controller
{
    public const string CookieName = "KirmiziFil.Visitor";
    private const string FlashKey = "VisitorFlash";
    private const string CodeEmailKey = "VisitorCodeEmail";

    private readonly IVisitorService _visitors;
    private readonly IVisitorTokenService _tokens;
    private readonly IVisitorPushService _push;

    public VisitorController(IVisitorService visitors, IVisitorTokenService tokens, IVisitorPushService push)
    {
        _visitors = visitors;
        _tokens = tokens;
        _push = push;
    }

    private string? VerifiedEmail => _tokens.ReadEmailToken(Request.Cookies[CookieName]);

    [HttpGet("kayitlarim")]
    public async Task<IActionResult> Index(string? t)
    {
        // E-postadaki bağlantı: çerezi yaz, adresi temizle (bağlantı tarayıcı geçmişinde kalmasın)
        if (!string.IsNullOrEmpty(t))
        {
            var fromLink = _tokens.ReadEmailToken(t);

            if (fromLink is null)
            {
                TempData[FlashKey] = SiteCulture.T("Bağlantının süresi dolmuş. E-postanı yazıp kod isteyebilirsin.");
            }
            else
            {
                SignIn(fromLink);
            }

            return RedirectToAction(nameof(Index));
        }

        var email = VerifiedEmail;
        var vm = new VisitorPageViewModel
        {
            Flash = TempData[FlashKey] as string,
            CodeEmail = TempData[CodeEmailKey] as string
        };

        if (email is not null)
        {
            vm.Registrations = await _visitors.GetRegistrationsAsync(email);
        }

        Response.Headers.CacheControl = "no-store";
        return View(vm);
    }

    [HttpPost("kayitlarim/kod")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> SendCode([FromForm] string? email)
    {
        if (string.IsNullOrWhiteSpace(email) || email.Length > 256 || !new EmailAddressAttribute().IsValid(email.Trim()))
        {
            TempData[FlashKey] = SiteCulture.T("Geçerli bir e-posta adresi yaz.");
            return RedirectToAction(nameof(Index));
        }

        var result = await _visitors.SendCodeAsync(email);

        TempData[CodeEmailKey] = email.Trim();
        TempData[FlashKey] = result.Succeeded
            ? SiteCulture.T("Bu adresle kayıt varsa 6 haneli kodu gönderdik. E-postanı (gerekirse gereksiz klasörünü) kontrol et.")
            : string.Join(" ", result.Errors);

        return RedirectToAction(nameof(Index));
    }

    [HttpPost("kayitlarim/dogrula")]
    [ValidateAntiForgeryToken]
    public IActionResult Verify([FromForm] string? email, [FromForm] string? code)
    {
        if (string.IsNullOrWhiteSpace(email) || string.IsNullOrWhiteSpace(code) || !_visitors.VerifyCode(email, code))
        {
            TempData[CodeEmailKey] = email?.Trim();
            TempData[FlashKey] = SiteCulture.T("Kod hatalı ya da süresi dolmuş. Yeniden dene ya da yeni kod iste.");
            return RedirectToAction(nameof(Index));
        }

        SignIn(email);
        return RedirectToAction(nameof(Index));
    }

    [HttpPost("kayitlarim/iptal")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Cancel([FromForm] RegistrationTarget target, [FromForm] int registrationId)
    {
        var email = VerifiedEmail;

        if (email is null)
        {
            return RedirectToAction(nameof(Index));
        }

        var result = await _visitors.CancelAsync(email, target, registrationId);
        TempData[FlashKey] = result.Succeeded ? result.Message : string.Join(" ", result.Errors);

        return RedirectToAction(nameof(Index));
    }

    [HttpPost("kayitlarim/cikis")]
    [ValidateAntiForgeryToken]
    public IActionResult Leave()
    {
        Response.Cookies.Delete(CookieName);
        TempData[FlashKey] = SiteCulture.T("Bu cihazda Kayıtlarım'dan çıktın. Bildirim izni verdiysen hatırlatmalar gelmeye devam eder.");
        return RedirectToAction(nameof(Index));
    }

    /// <summary>Tarayıcının bildirim aboneliğini kaydeder (JSON). Kayıt sonrası token ya da Kayıtlarım çerezi gerekir.</summary>
    [HttpPost("bildirim/abone")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Subscribe([FromBody] VisitorSubscribeModel model)
    {
        var result = await _push.SubscribeAsync(
            new PushSubscribeDto { Endpoint = model.Endpoint, P256dh = model.P256dh, Auth = model.Auth, UserAgent = model.UserAgent },
            VerifiedEmail,
            _tokens.ReadActivityToken(model.Token));

        return Json(new { ok = result.Succeeded, error = result.Errors.FirstOrDefault() });
    }

    [HttpPost("bildirim/birak")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Unsubscribe([FromBody] VisitorSubscribeModel model)
    {
        await _push.UnsubscribeAsync(model.Endpoint);
        return Json(new { ok = true });
    }

    private void SignIn(string email)
    {
        Response.Cookies.Append(CookieName, _tokens.CreateEmailToken(email), new CookieOptions
        {
            HttpOnly = true,
            Secure = Request.IsHttps,
            SameSite = SameSiteMode.Lax,
            IsEssential = true,
            MaxAge = VisitorTokenService.EmailLifetime
        });
    }
}
