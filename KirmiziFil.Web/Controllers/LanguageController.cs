using Microsoft.AspNetCore.Localization;
using Microsoft.AspNetCore.Mvc;

namespace KirmiziFil.Web.Controllers;

/// <summary>TR/EN düğmesi: seçilen dili çereze yazar (1 yıl) ve aynı sayfaya geri döner.</summary>
public class LanguageController : Controller
{
    [HttpGet("dil/{code}")]
    public IActionResult Set(string code, string? donus)
    {
        var uiCulture = code == "en" ? "en" : "tr-TR";

        Response.Cookies.Append(
            CookieRequestCultureProvider.DefaultCookieName,
            CookieRequestCultureProvider.MakeCookieValue(new RequestCulture("tr-TR", uiCulture)),
            new CookieOptions
            {
                Expires = DateTimeOffset.UtcNow.AddYears(1),
                IsEssential = true,
                SameSite = SameSiteMode.Lax,
                Secure = Request.IsHttps,
                HttpOnly = true
            });

        return LocalRedirect(!string.IsNullOrEmpty(donus) && Url.IsLocalUrl(donus) && !donus.StartsWith("/dil/") ? donus : "/");
    }
}
