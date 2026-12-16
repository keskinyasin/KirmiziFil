using KirmiziFil.Business.Services;
using KirmiziFil.Dto;
using KirmiziFil.Web.Localization;
using KirmiziFil.Web.ViewModels;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;

namespace KirmiziFil.Web.Controllers;

/// <summary>
/// Düzenleyen sayfası (/duzenleyen/{gizli-anahtar}): giriş yapmadan, kişiye özel bağlantıyla.
/// İlk girişte gizlilik taahhüdü; sonra kayıt listesi, WhatsApp/arama, e-posta ile mesaj ve yoklama.
/// Adreste gizli anahtar olduğu için sayfa önbelleğe alınmaz, arama motorlarına kapalıdır ve
/// başka sitelere yönlendiren bağlantılarda adres (referrer) gönderilmez.
/// </summary>
[Route("duzenleyen")]
public class OrganizerController : Controller
{
    private readonly IOrganizerAccessService _organizers;
    private readonly ISiteContentService _siteContent;

    public OrganizerController(IOrganizerAccessService organizers, ISiteContentService siteContent)
    {
        _organizers = organizers;
        _siteContent = siteContent;
    }

    public override void OnActionExecuting(ActionExecutingContext context)
    {
        Response.Headers["Referrer-Policy"] = "no-referrer";
        Response.Headers.CacheControl = "no-store";
        Response.Headers["X-Robots-Tag"] = "noindex, nofollow";
        base.OnActionExecuting(context);
    }

    [HttpGet("{token}")]
    public async Task<IActionResult> Index(string token)
    {
        var page = await BuildAsync(token);

        if (page is IActionResult invalid)
        {
            return invalid;
        }

        var model = (OrganizerPageViewModel)page;
        return View(model.Session.CanSeeParticipants ? "Index" : "Commitment", model);
    }

    [HttpPost("{token}/taahhut")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Accept(string token, bool accepted)
    {
        if (!accepted)
        {
            TempData["OrganizerError"] = SiteCulture.T("Devam etmek için taahhüdü okuyup kabul ettiğini işaretlemelisin.");
            return Redirect("/duzenleyen/" + token);
        }

        var result = await _organizers.AcceptCommitmentAsync(token);

        if (!result.Succeeded)
        {
            TempData["OrganizerError"] = string.Join(" ", result.Errors);
        }

        return Redirect("/duzenleyen/" + token);
    }

    [HttpPost("{token}/yoklama")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Attendance(string token, int registrationId, string? attended)
    {
        var result = await _organizers.SetAttendanceAsync(token, registrationId, Parse(attended));
        return Respond(token, result, $"#r{registrationId}");
    }

    [HttpPost("{token}/ders-yoklama")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> LessonAttendance(string token, int registrationId, int sessionId, string? attended)
    {
        var result = await _organizers.SetLessonAttendanceAsync(token, registrationId, sessionId, Parse(attended));
        return Respond(token, result, "#yoklama");
    }

    [HttpPost("{token}/mesaj")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Message(string token, [Bind(Prefix = "Message")] OrganizerMessageDto form)
    {
        var result = await _organizers.SendMessageAsync(token, form);

        if (result.Succeeded)
        {
            TempData["OrganizerMessage"] = result.Message;
            return Redirect($"/duzenleyen/{token}#mesaj");
        }

        var page = await BuildAsync(token);

        if (page is IActionResult invalid)
        {
            return invalid;
        }

        var model = (OrganizerPageViewModel)page;
        model.Message = form;
        ViewData["MessageError"] = string.Join(" ", result.Errors);
        return View("Index", model);
    }

    /// <summary>Sayfa modeli ya da geçersiz bağlantı sayfası.</summary>
    private async Task<object> BuildAsync(string token)
    {
        var (status, session) = await _organizers.OpenAsync(token);

        if (session is null)
        {
            Response.StatusCode = status == OrganizerOpenStatus.NotFound ? StatusCodes.Status404NotFound : StatusCodes.Status410Gone;
            return View("Invalid", new OrganizerInvalidViewModel { Status = status });
        }

        var texts = await _siteContent.GetTextsAsync();

        return new OrganizerPageViewModel
        {
            Token = token,
            Session = session,
            CommitmentTitle = texts["organizer.commitment.title"],
            CommitmentText = texts["organizer.commitment.text"]
        };
    }

    private IActionResult Respond(string token, OperationResultDto result, string anchor)
    {
        if (Request.Headers.XRequestedWith == "fetch")
        {
            return Json(new { ok = result.Succeeded, error = result.Errors.FirstOrDefault() });
        }

        if (!result.Succeeded)
        {
            TempData["OrganizerError"] = string.Join(" ", result.Errors);
        }

        return Redirect($"/duzenleyen/{token}{anchor}");
    }

    private static bool? Parse(string? value) => value switch
    {
        "true" => true,
        "false" => false,
        _ => null
    };
}
