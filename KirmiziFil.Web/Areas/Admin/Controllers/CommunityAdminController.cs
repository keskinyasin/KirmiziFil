using KirmiziFil.Business.Services;
using KirmiziFil.Dto;
using KirmiziFil.Entities;
using Microsoft.AspNetCore.Mvc;

namespace KirmiziFil.Web.Areas.Admin.Controllers;

/// <summary>Gönüllü ve destekçi üye başvuruları ("Topluluk" izni; kişisel veri içerir).</summary>
[RequirePermission(EditorPermissions.Community)]
[Route("admin/topluluk")]
public class CommunityAdminController : AdminControllerBase
{
    private readonly ICommunityService _community;

    public CommunityAdminController(ICommunityService community)
    {
        _community = community;
    }

    [HttpGet("")]
    public async Task<IActionResult> Index(CommunityApplicationType? tur, CommunityApplicationStatus? durum)
    {
        var items = await _community.GetAsync(tur, durum);

        if (durum is null)
        {
            items = items.Where(a => a.Status is CommunityApplicationStatus.New or CommunityApplicationStatus.Contacted).ToList();
        }

        ViewData["Type"] = tur;
        ViewData["Status"] = durum;
        ViewData["Counts"] = await _community.CountAsync();
        return View(items);
    }

    [HttpGet("{id:int}")]
    public async Task<IActionResult> Detail(int id)
    {
        var application = await _community.GetAsync(id);
        return application is null ? NotFound() : View(application);
    }

    [HttpPost("{id:int}")]
    public async Task<IActionResult> Detail(int id, CommunityApplicationStatus status, string? adminNote)
    {
        var result = await _community.UpdateAsync(id, status, adminNote);
        Flash(result.Succeeded ? result.Message! : string.Join(" ", result.Errors), !result.Succeeded);
        return Redirect($"/admin/topluluk/{id}");
    }

    [HttpPost("{id:int}/sil")]
    public async Task<IActionResult> Delete(int id)
    {
        var result = await _community.DeleteAsync(id);
        Flash(result.Succeeded ? result.Message! : string.Join(" ", result.Errors), !result.Succeeded);
        return Redirect("/admin/topluluk");
    }
}
