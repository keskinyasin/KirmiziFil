using KirmiziFil.Business.Services;
using Microsoft.AspNetCore.Mvc;

namespace KirmiziFil.Web.Controllers;

/// <summary>Site içi arama: /ara?q=… sonuç sayfası ve arama kutusundaki öneriler.</summary>
[Route("ara")]
public class SearchController : Controller
{
    private readonly ISearchService _search;

    public SearchController(ISearchService search)
    {
        _search = search;
    }

    [HttpGet("")]
    public async Task<IActionResult> Index(string? q)
    {
        var query = (q ?? "").Trim();

        if (query.Length > 100)
        {
            query = query[..100];
        }

        var result = await _search.SearchAsync(query);

        if (query.Length >= 2)
        {
            await _search.LogAsync(query, result.Total);
        }

        return View(result);
    }

    /// <summary>Yazarken çıkan öneriler (JSON).</summary>
    [HttpGet("oneri")]
    public async Task<IActionResult> Suggest(string? q)
    {
        Response.Headers.CacheControl = "no-store";
        var query = (q ?? "").Trim();

        if (query.Length is < 2 or > 100)
        {
            return Json(Array.Empty<object>());
        }

        return Json(await _search.SuggestAsync(query));
    }
}
