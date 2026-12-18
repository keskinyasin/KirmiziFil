using System.Globalization;
using System.Text;
using System.Text.Json;
using KirmiziFil.Business.Services;
using KirmiziFil.Dto;
using KirmiziFil.Entities;
using KirmiziFil.Web.Areas.Admin.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using QRCoder;

namespace KirmiziFil.Web.Areas.Admin.Controllers;

/// <summary>
/// Atölye ve etkinlik kayıtları: liste, elle ekleme, iptal (bekleme listesinden sıradakini alır),
/// geri alma, bekleme listesinden onaylama, yoklama, yazdırma, Excel'e aktarma ve QR kod.
/// Kişisel veri içerdiği için yalnızca Yönetici rolü görebilir.
/// </summary>
[Route("admin/{kind:regex(^(atolyeler|kurslar|etkinlikler)$)}/{id:int}/kayitlar")]
[Authorize(Roles = AppRoles.Admin)]
public class RegistrationsController : AdminControllerBase
{
    private static readonly CultureInfo Turkish = new("tr-TR");

    private const string NewLinkKey = "OrganizerNewLink";

    private readonly IRegistrationAdminService _registrations;
    private readonly IOrganizerAccessService _organizers;

    public RegistrationsController(IRegistrationAdminService registrations, IOrganizerAccessService organizers)
    {
        _registrations = registrations;
        _organizers = organizers;
    }

    private static RegistrationTarget TargetOf(string kind) =>
        kind is "atolyeler" or "kurslar" ? RegistrationTarget.Workshop : RegistrationTarget.Event;

    [HttpGet("")]
    public async Task<IActionResult> Index(string kind, int id)
    {
        var list = await _registrations.GetListAsync(TargetOf(kind), id);

        if (list is null)
        {
            return NotFound();
        }

        return View(await PageAsync(kind, list));
    }

    [HttpPost("ekle")]
    public async Task<IActionResult> Add(string kind, int id, [Bind(Prefix = "NewRegistration")] ManualRegistrationFormModel form)
    {
        var target = TargetOf(kind);

        if (ModelState.IsValid)
        {
            var result = await _registrations.AddAsync(target, id, form.ToDto());

            if (result.Succeeded)
            {
                Flash(result.Message ?? "Kayıt eklendi.");
                return Redirect($"/admin/{kind}/{id}/kayitlar");
            }

            AddModelErrors(result.Errors);
        }

        var list = await _registrations.GetListAsync(target, id);

        if (list is null)
        {
            return NotFound();
        }

        var page = await PageAsync(kind, list);
        page.NewRegistration = form;
        return View(nameof(Index), page);
    }

    [HttpPost("{registrationId:int}/iptal")]
    public Task<IActionResult> Cancel(string kind, int id, int registrationId) =>
        RunAsync(kind, id, registrationId, () => _registrations.CancelAsync(TargetOf(kind), id, registrationId));

    [HttpPost("{registrationId:int}/geri-al")]
    public Task<IActionResult> Restore(string kind, int id, int registrationId) =>
        RunAsync(kind, id, registrationId, () => _registrations.RestoreAsync(TargetOf(kind), id, registrationId));

    [HttpPost("{registrationId:int}/onayla")]
    public Task<IActionResult> Confirm(string kind, int id, int registrationId, bool overCapacity) =>
        RunAsync(kind, id, registrationId, () => _registrations.ConfirmAsync(TargetOf(kind), id, registrationId, overCapacity));

    /// <summary>Rezervasyon ücreti: "Ödendi" (kişiye onay e-postası) ya da işareti kaldır.</summary>
    [HttpPost("{registrationId:int}/odeme")]
    public Task<IActionResult> Payment(string kind, int id, int registrationId, bool paid) =>
        RunAsync(kind, id, registrationId, () => _registrations.SetPaidAsync(TargetOf(kind), id, registrationId, paid));

    [HttpPost("{registrationId:int}/yoklama")]
    public Task<IActionResult> Attendance(string kind, int id, int registrationId, bool? attended) =>
        RunAsync(kind, id, registrationId, () => _registrations.SetAttendanceAsync(TargetOf(kind), id, registrationId, attended), quiet: true);

    // ---- Düzenleyen erişimi (gizli bağlantı)

    [HttpPost("duzenleyen")]
    public async Task<IActionResult> AddOrganizer(string kind, int id, [Bind(Prefix = "NewOrganizer")] OrganizerAccessFormModel form)
    {
        if (!ModelState.IsValid)
        {
            Flash(string.Join(" ", ModelState.Values.SelectMany(v => v.Errors).Select(e => e.ErrorMessage)), isError: true);
            return Redirect($"/admin/{kind}/{id}/kayitlar#duzenleyen");
        }

        var result = await _organizers.CreateAsync(TargetOf(kind), id, form.ToDto(), SiteRoot, CurrentUserId);
        return LinkResult(kind, id, result);
    }

    [HttpPost("duzenleyen/{accessId:int}/yenile")]
    public async Task<IActionResult> RenewOrganizer(string kind, int id, int accessId, DateTime? expiresAt)
    {
        var result = await _organizers.RenewAsync(TargetOf(kind), id, accessId, expiresAt, SiteRoot);
        return LinkResult(kind, id, result);
    }

    [HttpPost("duzenleyen/{accessId:int}/kapat")]
    public async Task<IActionResult> RevokeOrganizer(string kind, int id, int accessId)
    {
        var result = await _organizers.RevokeAsync(TargetOf(kind), id, accessId);
        Flash(result.Succeeded ? result.Message ?? "" : string.Join(" ", result.Errors), !result.Succeeded);
        return Redirect($"/admin/{kind}/{id}/kayitlar#duzenleyen");
    }

    private IActionResult LinkResult(string kind, int id, OrganizerLinkResultDto result)
    {
        if (!result.Succeeded)
        {
            Flash(result.Error ?? "Bağlantı oluşturulamadı.", isError: true);
        }
        else
        {
            // Bağlantı veritabanında saklanmaz: yalnızca bir sonraki sayfa gösteriminde görünür
            TempData[NewLinkKey] = JsonSerializer.Serialize(result);
        }

        return Redirect($"/admin/{kind}/{id}/kayitlar#duzenleyen");
    }

    private string SiteRoot => $"{Request.Scheme}://{Request.Host}{Request.PathBase}";

    /// <summary>Atölye/etkinliği iptal eder ve kayıtlılara e-posta gönderir.</summary>
    [HttpPost("iptal-et")]
    public async Task<IActionResult> CancelActivity(string kind, int id, string? message)
    {
        var result = await _registrations.CancelActivityAsync(TargetOf(kind), id, message ?? "");
        Flash(result.Succeeded ? result.Message ?? "İptal edildi." : string.Join(" ", result.Errors), !result.Succeeded);
        return Redirect($"/admin/{kind}/{id}/kayitlar");
    }

    [HttpPost("iptali-geri-al")]
    public async Task<IActionResult> UndoCancelActivity(string kind, int id)
    {
        var result = await _registrations.UndoCancelActivityAsync(TargetOf(kind), id);
        Flash(result.Succeeded ? result.Message ?? "" : string.Join(" ", result.Errors), !result.Succeeded);
        return Redirect($"/admin/{kind}/{id}/kayitlar");
    }

    [HttpPost("yine-de-yap")]
    public async Task<IActionResult> GoAhead(string kind, int id)
    {
        var result = await _registrations.GoAheadAsync(TargetOf(kind), id);
        Flash(result.Succeeded ? result.Message ?? "" : string.Join(" ", result.Errors), !result.Succeeded);
        return Redirect($"/admin/{kind}/{id}/kayitlar");
    }

    [HttpGet("yazdir")]
    public async Task<IActionResult> Print(string kind, int id)
    {
        var list = await _registrations.GetListAsync(TargetOf(kind), id);

        return list is null
            ? NotFound()
            : View(new RegistrationsPageViewModel { Kind = kind, List = list });
    }

    /// <summary>Excel'in Türkçe ayarlarıyla doğrudan açılan CSV (noktalı virgül, UTF-8 BOM).</summary>
    [HttpGet("disa-aktar")]
    public async Task<IActionResult> Export(string kind, int id)
    {
        var list = await _registrations.GetListAsync(TargetOf(kind), id);

        if (list is null)
        {
            return NotFound();
        }

        static string Cell(string? value)
        {
            value ??= "";
            return value.IndexOfAny(new[] { ';', '"', '\n', '\r' }) >= 0
                ? "\"" + value.Replace("\"", "\"\"") + "\""
                : value;
        }

        var csv = new StringBuilder();
        csv.AppendLine("Sıra;Ad Soyad;E-posta;Telefon;Durum;Kayıt tarihi;Kaynak;Yoklama;Rezervasyon ücreti;Ödeme;Havale kodu;Not");

        var order = 0;

        foreach (var r in list.Items
                     .OrderBy(i => i.Status == RegistrationStatus.Confirmed ? 0 : i.Status == RegistrationStatus.Waitlisted ? 1 : 2)
                     .ThenBy(i => i.CreatedAt))
        {
            var status = r.Status switch
            {
                RegistrationStatus.Confirmed => "Onaylı",
                RegistrationStatus.Waitlisted => $"Bekleme listesi ({r.QueuePosition}. sıra)",
                _ => "İptal"
            };

            var attendance = r.Attended switch { true => "Geldi", false => "Gelmedi", _ => "" };
            var payment = !(r.DepositAmount > 0) ? ""
                : r.PaidAt is DateTime paidAt ? "Ödendi " + paidAt.ToString("dd.MM.yyyy HH:mm", Turkish)
                : r.Status == RegistrationStatus.Confirmed ? "Bekleniyor" + (r.PaymentDueAt is DateTime due ? " (son " + due.ToString("dd.MM.yyyy HH:mm", Turkish) + ")" : "")
                : "";

            csv.AppendLine(string.Join(";",
                ++order,
                Cell(r.FullName),
                Cell(r.Email),
                Cell(r.Phone),
                Cell(status),
                r.CreatedAt.ToString("dd.MM.yyyy HH:mm", Turkish),
                Cell(r.Source == RegistrationSources.Panel ? "Elle eklendi" : "Site"),
                attendance,
                r.DepositAmount > 0 ? r.DepositAmount.Value.ToString("0.##", Turkish) : "",
                Cell(payment),
                Cell(r.PaymentReference),
                Cell(r.Note)));
        }

        var bytes = Encoding.UTF8.GetPreamble().Concat(Encoding.UTF8.GetBytes(csv.ToString())).ToArray();
        var fileName = $"kayitlar-{Slugify(list.Title)}-{DateTime.Now:yyyyMMdd}.csv";

        return File(bytes, "text/csv; charset=utf-8", fileName);
    }

    /// <summary>Sitedeki kayıt formuna giden QR kod (PNG). Kaynak istatistiklerde "qr" olarak görünür.</summary>
    [HttpGet("qr")]
    public async Task<IActionResult> Qr(string kind, int id)
    {
        var list = await _registrations.GetListAsync(TargetOf(kind), id);

        if (list is null)
        {
            return NotFound();
        }

        var url = $"{Request.Scheme}://{Request.Host}{list.PublicPath}?utm_source=qr#kayit";

        using var generator = new QRCodeGenerator();
        using var data = generator.CreateQrCode(url, QRCodeGenerator.ECCLevel.Q);
        var png = new PngByteQRCode(data).GetGraphic(20);

        return File(png, "image/png", $"qr-{Slugify(list.Title)}.png");
    }

    private async Task<IActionResult> RunAsync(string kind, int id, int registrationId, Func<Task<OperationResultDto>> action, bool quiet = false)
    {
        var result = await action();

        if (!result.Succeeded)
        {
            Flash(string.Join(" ", result.Errors), isError: true);
        }
        else if (!quiet && !string.IsNullOrEmpty(result.Message))
        {
            Flash(result.Message);
        }

        return Redirect($"/admin/{kind}/{id}/kayitlar#r{registrationId}");
    }

    private async Task<RegistrationsPageViewModel> PageAsync(string kind, RegistrationListDto list)
    {
        OrganizerLinkResultDto? newLink = null;

        if (TempData[NewLinkKey] is string json)
        {
            try
            {
                newLink = JsonSerializer.Deserialize<OrganizerLinkResultDto>(json);
            }
            catch (JsonException)
            {
                newLink = null;
            }
        }

        return new RegistrationsPageViewModel
        {
            Kind = kind,
            List = list,
            CancellationMessage = list.CancellationMessage ?? _registrations.DefaultCancellationMessage(list),
            Organizers = await _organizers.GetForAsync(list.Target, list.TargetId),
            NewLink = newLink
        };
    }

    private static string Slugify(string text) => KirmiziFil.Business.Content.SlugGenerator.From(text);
}
