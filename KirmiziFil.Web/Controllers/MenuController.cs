using KirmiziFil.Business.Services;
using Microsoft.AspNetCore.Mvc;

namespace KirmiziFil.Web.Controllers;

/// <summary>Kafedeki vegan menü. Masalardaki QR kodu bu sayfayı açar.</summary>
[Route("menu")]
public class MenuController : Controller
{
    private readonly IMenuService _menu;

    public MenuController(IMenuService menu)
    {
        _menu = menu;
    }

    [HttpGet("")]
    public async Task<IActionResult> Index()
    {
        // "Bugün yok" değişince hemen görünsün
        Response.Headers.CacheControl = "no-cache";
        return View(await _menu.GetAsync(includeHidden: false));
    }
}
