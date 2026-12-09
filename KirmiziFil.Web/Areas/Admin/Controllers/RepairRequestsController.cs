using KirmiziFil.Business.Services;
using KirmiziFil.Entities;
using KirmiziFil.Web.Areas.Admin.Models;
using Microsoft.AspNetCore.Mvc;

namespace KirmiziFil.Web.Areas.Admin.Controllers;

/// <summary>
/// Sitedeki Repair formundan gelen onarım başvuruları: liste, iletişim, durum ve ekip notu.
/// Kişisel veri içerdiği için yalnızca yöneticiler ve "Repair başvuruları" izni olan editörler görür.
/// </summary>
[RequirePermission(EditorPermissions.Repair)]
[Route("admin/repair")]
public class RepairRequestsController : AdminControllerBase
{
    private readonly IRepairAdminService _repair;

    public RepairRequestsController(IRepairAdminService repair)
    {
        _repair = repair;
    }

    [HttpGet("")]
    public async Task<IActionResult> Index(RepairRequestStatus? durum, int sayfa = 1)
    {
        return View(new RepairListViewModel
        {
            Status = durum,
            Result = await _repair.GetPageAsync(durum, sayfa),
            Counts = await _repair.CountByStatusAsync()
        });
    }

    [HttpGet("{id:int}")]
    public async Task<IActionResult> Detail(int id)
    {
        var request = await _repair.GetAsync(id);

        if (request is null)
        {
            return NotFound();
        }

        return View(new RepairDetailViewModel
        {
            Request = request,
            Status = request.Status,
            AdminNote = request.AdminNote
        });
    }

    [HttpPost("{id:int}")]
    public async Task<IActionResult> Detail(int id, RepairRequestStatus status, string? adminNote)
    {
        if (adminNote?.Length > 1000)
        {
            Flash("Not en fazla 1000 karakter olabilir.", isError: true);
            return RedirectToAction(nameof(Detail), new { id });
        }

        if (!await _repair.UpdateAsync(id, status, adminNote))
        {
            return NotFound();
        }

        Flash("Kaydedildi.");
        return RedirectToAction(nameof(Detail), new { id });
    }
}
