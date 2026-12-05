using KirmiziFil.Business.Services;
using KirmiziFil.Web.Areas.Admin.Models;
using Microsoft.AspNetCore.Mvc;

namespace KirmiziFil.Web.Areas.Admin.Controllers;

[Route("admin")]
public class DashboardController : AdminControllerBase
{
    private readonly ISiteContentService _siteContent;

    public DashboardController(ISiteContentService siteContent)
    {
        _siteContent = siteContent;
    }

    [HttpGet("")]
    public async Task<IActionResult> Index()
    {
        var items = await _siteContent.GetItemsAsync();

        return View(new DashboardViewModel
        {
            TextCount = items.Count,
            CustomizedTextCount = items.Count(i => i.IsCustomized)
        });
    }
}
