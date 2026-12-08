using KirmiziFil.Business.Services;
using KirmiziFil.Entities;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace KirmiziFil.Web.Areas.Admin.Controllers;

/// <summary>
/// Kurslarda ders ders yoklama, devam oranı ve katılım sertifikaları.
/// Kişisel veri içerdiği için kayıt listesi gibi yalnızca Yönetici rolü görebilir.
/// </summary>
[Route("admin/kurslar/{id:int}/yoklama")]
[Authorize(Roles = AppRoles.Admin)]
public class CourseAttendanceController : AdminControllerBase
{
    private readonly ICourseAttendanceService _attendance;

    public CourseAttendanceController(ICourseAttendanceService attendance)
    {
        _attendance = attendance;
    }

    [HttpGet("")]
    public async Task<IActionResult> Index(int id)
    {
        var model = await _attendance.GetAsync(id);
        return model is null ? NotFound() : View(model);
    }

    /// <summary>Tek bir işaret (sayfa yenilenmeden, JSON).</summary>
    [HttpPost("isaretle")]
    public async Task<IActionResult> Mark(int id, int registrationId, int sessionId, string? attended)
    {
        bool? value = attended switch
        {
            "true" => true,
            "false" => false,
            _ => null
        };

        var result = await _attendance.SetAsync(id, registrationId, sessionId, value);
        return Json(new { ok = result.Succeeded, error = result.Errors.FirstOrDefault() });
    }

    [HttpGet("sertifikalar")]
    public Task<IActionResult> Certificates(int id) => PrintAsync(id, null);

    [HttpGet("sertifika/{registrationId:int}")]
    public Task<IActionResult> Certificate(int id, int registrationId) => PrintAsync(id, registrationId);

    private async Task<IActionResult> PrintAsync(int id, int? registrationId)
    {
        var (certificates, error) = await _attendance.GetCertificatesAsync(id, registrationId);

        if (error is not null)
        {
            Flash(error, isError: true);
            return RedirectToAction(nameof(Index), new { id });
        }

        return View("Certificates", certificates);
    }
}
