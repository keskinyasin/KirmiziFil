using System.Globalization;
using System.Text.RegularExpressions;
using KirmiziFil.Business.Cash;
using KirmiziFil.Business.Identity;
using KirmiziFil.Dto;
using KirmiziFil.Entities;
using KirmiziFil.Web.Areas.Admin.Models;
using Microsoft.AspNetCore.Mvc;

namespace KirmiziFil.Web.Areas.Admin.Controllers;

/// <summary>
/// Kasa: haftalık gelir-gider-bahşiş, devir ve pay hesabı. Görmek için "Kasa – okuma" ya da "Kasa – yazma" izni gerekir;
/// dönemi kapatma, paylar, ayarlar ve içe aktarma yalnızca yöneticide.
/// </summary>
[RequirePermission(EditorPermissionSets.Cash)]
[Route("admin/kasa")]
public partial class CashController : AdminControllerBase
{
    private static readonly CultureInfo Turkish = new("tr-TR");

    private readonly ICashService _cash;
    private readonly ICashExcelService _excel;
    private readonly IWebHostEnvironment _environment;
    private readonly ICashSheetQueue _sheet;
    private readonly CashSheetStatus _sheetStatus;

    public CashController(ICashService cash, ICashExcelService excel, IWebHostEnvironment environment,
        ICashSheetQueue sheet, CashSheetStatus sheetStatus)
    {
        _cash = cash;
        _excel = excel;
        _environment = environment;
        _sheet = sheet;
        _sheetStatus = sheetStatus;
    }

    private bool IsAdmin => User.IsInRole(AppRoles.Admin);

    private CashActorDto Actor => new()
    {
        UserId = CurrentUserId,
        IsAdmin = IsAdmin,
        CanWrite = User.Can(EditorPermissions.CashWrite)
    };

    // ================= Dönem ekranı ve hızlı ekleme =================

    [HttpGet("")]
    public async Task<IActionResult> Index(int? donem, CashEntryType? tur)
    {
        var page = await _cash.GetPeriodPageAsync(donem, Actor);

        if (page is null)
        {
            return NotFound();
        }

        return View(new CashIndexViewModel
        {
            Page = page,
            IsAdmin = IsAdmin,
            CanWrite = Actor.CanWrite,
            Form = new CashEntryFormModel { Type = tur ?? CashEntryType.Income, Date = DefaultDate(page.Period) },
            SheetEnabled = _sheet.IsEnabled,
            SheetStatus = _sheetStatus
        });
    }

    [HttpPost("kayit")]
    public async Task<IActionResult> Add(int? donem, [Bind(Prefix = "Form")] CashEntryFormModel form)
    {
        var amount = ReadAmount(form);

        if (ModelState.IsValid)
        {
            var result = await _cash.SaveEntryAsync(null, form.ToDto(amount), Actor);

            if (result.Succeeded)
            {
                _sheet.Enqueue(form.Date);
                Flash(result.Message!);
                return Redirect($"/admin/kasa?donem={result.Id}&tur={form.Type}#kayitlar");
            }

            AddModelErrors(result.Errors);
        }

        var page = await _cash.GetPeriodPageAsync(donem, Actor);

        if (page is null)
        {
            return NotFound();
        }

        return View("Index", new CashIndexViewModel
        {
            Page = page, IsAdmin = IsAdmin, CanWrite = Actor.CanWrite, Form = form, HasFormErrors = true,
            SheetEnabled = _sheet.IsEnabled, SheetStatus = _sheetStatus
        });
    }

    [HttpGet("kayit/{id:int}")]
    public async Task<IActionResult> Entry(int id)
    {
        var entry = await _cash.GetEntryAsync(id);

        if (entry is null)
        {
            return NotFound();
        }

        return View(await EntryModelAsync(id, entry, CashEntryFormModel.FromDto(entry)));
    }

    [HttpPost("kayit/{id:int}")]
    public async Task<IActionResult> Entry(int id, [Bind(Prefix = "Form")] CashEntryFormModel form)
    {
        var entry = await _cash.GetEntryAsync(id);

        if (entry is null)
        {
            return NotFound();
        }

        var amount = ReadAmount(form);

        if (ModelState.IsValid)
        {
            var result = await _cash.SaveEntryAsync(id, form.ToDto(amount), Actor);

            if (result.Succeeded)
            {
                _sheet.Enqueue(entry.Date); // tarih değiştiyse eski hafta da
                _sheet.Enqueue(form.Date);
                Flash(result.Message!);
                return Redirect($"/admin/kasa?donem={result.Id}#kayit-{id}");
            }

            AddModelErrors(result.Errors);
        }

        return View(await EntryModelAsync(id, entry, form));
    }

    [HttpPost("kayit/{id:int}/sil")]
    public async Task<IActionResult> Delete(int id)
    {
        var entry = await _cash.GetEntryAsync(id);
        var result = await _cash.DeleteEntryAsync(id, Actor);

        if (result.Succeeded && entry is not null)
        {
            _sheet.Enqueue(entry.Date);
        }

        Flash(result.Succeeded ? result.Message! : string.Join(" ", result.Errors), !result.Succeeded);
        return Redirect(result.Id is int period ? $"/admin/kasa?donem={period}#kayitlar" : "/admin/kasa");
    }

    // ================= Haftalık toplu giriş =================

    [HttpGet("toplu")]
    public async Task<IActionResult> Batch(int? donem)
    {
        var page = await _cash.GetPeriodPageAsync(donem, Actor);

        if (page is null)
        {
            return NotFound();
        }

        if (!page.CanEdit)
        {
            Flash(Actor.CanWrite ? "Bu dönem kapatıldı; değişiklik için yöneticiye yaz." : "Kasaya yazma iznin yok.", isError: true);
            return Redirect($"/admin/kasa?donem={page.Period.Id}");
        }

        return View(BatchModel(page, null));
    }

    [HttpPost("toplu")]
    public async Task<IActionResult> Batch(int donem, List<CashBatchRow>? rows)
    {
        var page = await _cash.GetPeriodPageAsync(donem, Actor);

        if (page is null)
        {
            return NotFound();
        }

        rows ??= new List<CashBatchRow>();
        var entries = new List<CashEntryEditDto>();
        var errors = new List<string>();
        DateTime? lastDate = null;

        for (var i = 0; i < rows.Count; i++)
        {
            var row = rows[i];
            var n = i + 1;

            if (row.IsEmpty)
            {
                continue;
            }

            // Tarihi boş satır, üstteki satırın tarihini alır (Excel'de "-" yazılan satırlar gibi)
            var date = row.Date ?? lastDate;

            if (date is null)
            {
                errors.Add($"{n}. satır: tarih seç.");
                continue;
            }

            lastDate = date;
            var amounts = new List<(CashEntryType Type, string? Text, string Name)>
            {
                (CashEntryType.Income, row.Income, "gelir"),
                (CashEntryType.Tip, row.Tip, "bahşiş"),
                (CashEntryType.Expense, row.Expense, "gider")
            }.Where(a => !string.IsNullOrWhiteSpace(a.Text)).ToList();

            if (amounts.Count == 0)
            {
                errors.Add($"{n}. satır (“{row.Description?.Trim()}”): gelir, bahşiş ya da gider tutarı yaz.");
                continue;
            }

            foreach (var (type, text, name) in amounts)
            {
                if (!CashFormat.TryParseAmount(text, out var amount))
                {
                    errors.Add($"{n}. satır: {name} tutarı anlaşılmadı (“{text}”). Örn. 85 ya da 1.250,50.");
                    continue;
                }

                entries.Add(new CashEntryEditDto
                {
                    Date = date.Value,
                    Type = type,
                    Amount = amount,
                    Description = row.Description ?? "",
                    CategoryId = row.CategoryId
                });
            }
        }

        if (errors.Count == 0)
        {
            var result = await _cash.SaveBatchAsync(page.Period.Id, entries, Actor);

            if (result.Succeeded)
            {
                _sheet.Enqueue(page.Period.StartDate);
                Flash(result.Message!);
                return Redirect($"/admin/kasa?donem={result.Id}#kayitlar");
            }

            errors.AddRange(result.Errors);
        }

        AddModelErrors(errors);
        return View(BatchModel(page, rows));
    }

    private static CashBatchViewModel BatchModel(CashPeriodPageDto page, List<CashBatchRow>? rows)
    {
        if (rows is null)
        {
            // İlk satır bugünle (dönem dışındaysak dönemin ilk günüyle) başlar; alttakiler "↑ aynı"
            rows = new List<CashBatchRow> { new() { Date = DefaultDate(page.Period) } };
        }

        while (rows.Count < CashBatchViewModel.DefaultRows)
        {
            rows.Add(new CashBatchRow());
        }

        return new CashBatchViewModel
        {
            Period = page.Period,
            Categories = page.Categories,
            Suggestions = page.RecentDescriptions,
            Rows = rows
        };
    }

    // ================= Google tablo =================

    /// <summary>Bu dönemi (ya da yöneticide tüm dönemleri) Google tabloya yeniden gönderir.</summary>
    [HttpPost("drive")]
    public IActionResult SendToSheet(int? donem, DateTime? tarih, bool tumu = false)
    {
        if (!_sheet.IsEnabled)
        {
            Flash("Google tablo bağlantısı ayarlanmamış.", isError: true);
        }
        else if (tumu && IsAdmin)
        {
            _sheet.EnqueueAll();
            Flash("Bütün dönemler Google tabloya gönderiliyor; birkaç dakika sürebilir.");
        }
        else if (Actor.CanWrite && tarih is DateTime day)
        {
            _sheet.Enqueue(day);
            Flash("Bu hafta Google tabloya gönderiliyor.");
        }

        return Redirect(donem is int id ? $"/admin/kasa?donem={id}" : tumu ? "/admin/kasa/ayarlar" : "/admin/kasa");
    }

    // ================= Dönem (yönetici) =================

    [HttpPost("donem/{id:int}/kapat")]
    public async Task<IActionResult> Close(int id)
    {
        var result = await _cash.ClosePeriodAsync(id, Actor);
        Flash(result.Succeeded ? result.Message! : string.Join(" ", result.Errors), !result.Succeeded);
        return Redirect($"/admin/kasa?donem={id}");
    }

    [HttpPost("donem/{id:int}/ac")]
    public async Task<IActionResult> Reopen(int id)
    {
        var result = await _cash.ReopenPeriodAsync(id, Actor);
        Flash(result.Succeeded ? result.Message! : string.Join(" ", result.Errors), !result.Succeeded);
        return Redirect($"/admin/kasa?donem={id}");
    }

    [HttpPost("donem/{id:int}")]
    public async Task<IActionResult> UpdatePeriod(int id, string? devir, string? acilis, string? not)
    {
        if (!TryMoney(devir, out var carry, allowZero: true))
        {
            Flash("Devir tutarını anlaşılır yaz (örn. 1000).", isError: true);
            return Redirect($"/admin/kasa?donem={id}");
        }

        decimal? opening = null;

        if (!string.IsNullOrWhiteSpace(acilis))
        {
            if (!TryMoney(acilis, out var value, allowZero: true))
            {
                Flash("Açılış tutarını anlaşılır yaz ya da boş bırak.", isError: true);
                return Redirect($"/admin/kasa?donem={id}");
            }

            opening = value;
        }

        var result = await _cash.UpdatePeriodAsync(id, carry, opening, not, Actor);
        Flash(result.Succeeded ? result.Message! : string.Join(" ", result.Errors), !result.Succeeded);
        return Redirect($"/admin/kasa?donem={id}");
    }

    // ================= Excel indir =================

    /// <summary>donem: tek dönem; yoksa baslangic–bitis; ikisi de yoksa tüm kasa.</summary>
    [HttpGet("indir")]
    public async Task<IActionResult> Download(int? donem, DateTime? baslangic, DateTime? bitis)
    {
        DateTime from, to;

        if (donem is int id)
        {
            var page = await _cash.GetPeriodPageAsync(id, Actor);

            if (page is null)
            {
                return NotFound();
            }

            (from, to) = (page.Period.StartDate, page.Period.EndDate);
        }
        else if (baslangic is DateTime b && bitis is DateTime e && e >= b)
        {
            (from, to) = (b, e);
        }
        else if (await _cash.GetRangeAsync() is { } range)
        {
            (from, to) = range;
        }
        else
        {
            Flash("Kasada henüz kayıt yok.", isError: true);
            return Redirect("/admin/kasa");
        }

        var bytes = await _excel.ExportAsync(from, to, Actor);
        var name = from.Date == to.Date
            ? $"kirmizifil-kasa-{from:yyyy-MM-dd}.xlsx"
            : $"kirmizifil-kasa-{from:yyyy-MM-dd}_{to:yyyy-MM-dd}.xlsx";

        return File(bytes, "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet", name);
    }

    // ================= İstatistik =================

    [HttpGet("istatistik")]
    public async Task<IActionResult> Stats(string? aralik)
    {
        var key = CashStatsViewModel.Ranges.Any(r => r.Key == aralik) ? aralik! : "3-ay";
        var today = DateTime.Today;
        var all = await _cash.GetRangeAsync();

        var (from, to) = key switch
        {
            "bu-ay" => (new DateTime(today.Year, today.Month, 1), today),
            "bu-yil" => (new DateTime(today.Year, 1, 1), today),
            "tumu" => all is { } r ? (r.From, r.To) : (today, today),
            _ => (new DateTime(today.Year, today.Month, 1).AddMonths(-2), today)
        };

        return View(new CashStatsViewModel { Stats = await _cash.GetStatsAsync(from, to, Actor), Range = key, IsAdmin = IsAdmin });
    }

    // ================= Ayarlar (yönetici) =================

    [HttpGet("ayarlar")]
    public async Task<IActionResult> Settings()
    {
        if (!IsAdmin)
        {
            return Forbid();
        }

        return View(await SettingsModelAsync(null));
    }

    [HttpPost("ayarlar")]
    public async Task<IActionResult> Settings(string? devir, List<CashShareholderFormRow>? rows)
    {
        if (!IsAdmin)
        {
            return Forbid();
        }

        rows ??= new List<CashShareholderFormRow>();
        var errors = new List<string>();
        var shareholders = new List<CashShareholderDto>();

        if (!TryMoney(devir, out var carry, allowZero: true))
        {
            errors.Add("Devir tutarını anlaşılır yaz (örn. 1000).");
        }

        foreach (var row in rows.Where(r => !string.IsNullOrWhiteSpace(r.Name)))
        {
            if (!TryPercent(row.IncomePercent, out var income) || !TryPercent(row.TipPercent, out var tip))
            {
                errors.Add($"{row.Name!.Trim()}: oranları 0–100 arası sayı olarak yaz.");
                continue;
            }

            shareholders.Add(new CashShareholderDto { Name = row.Name!.Trim(), IncomeShare = income / 100, TipShare = tip / 100 });
        }

        if (errors.Count == 0)
        {
            var result = await _cash.SaveSettingsAsync(carry, shareholders, Actor);

            if (result.Succeeded)
            {
                Flash(result.Message!);
                return Redirect("/admin/kasa/ayarlar");
            }

            errors.AddRange(result.Errors);
        }

        AddModelErrors(errors);
        var model = await SettingsModelAsync(rows);
        model.DefaultCarryOver = devir;
        return View(model);
    }

    [HttpPost("ayarlar/kategori")]
    public async Task<IActionResult> SaveCategory(int? id, string? ad, CashEntryType tur, bool arsiv)
    {
        var result = await _cash.SaveCategoryAsync(id, ad ?? "", tur, arsiv, Actor);
        Flash(result.Succeeded ? result.Message! : string.Join(" ", result.Errors), !result.Succeeded);
        return Redirect("/admin/kasa/ayarlar#kategoriler");
    }

    // ================= Excel'den içe aktar (yönetici) =================

    [HttpGet("ice-aktar")]
    public IActionResult Import()
    {
        return IsAdmin ? View(new CashImportViewModel()) : (IActionResult)Forbid();
    }

    [HttpPost("ice-aktar")]
    [RequestSizeLimit(10_000_000)]
    public async Task<IActionResult> Import(IFormFile? file, [Bind(Prefix = "Options")] CashImportOptionsDto options)
    {
        if (!IsAdmin)
        {
            return Forbid();
        }

        if (file is null || file.Length == 0 || !file.FileName.EndsWith(".xlsx", StringComparison.OrdinalIgnoreCase))
        {
            ModelState.AddModelError("", "Bir .xlsx dosyası seç.");
            return View(new CashImportViewModel { Options = options });
        }

        var token = Guid.NewGuid().ToString("N");
        Directory.CreateDirectory(ImportFolder);

        await using (var target = System.IO.File.Create(ImportPath(token)))
        {
            await file.CopyToAsync(target);
        }

        await System.IO.File.WriteAllTextAsync(ImportPath(token) + ".name", Path.GetFileName(file.FileName));
        return await PreviewAsync(token, options);
    }

    [HttpPost("ice-aktar/{token}")]
    public async Task<IActionResult> ImportConfirm(string token, string? islem, [Bind(Prefix = "Options")] CashImportOptionsDto options)
    {
        if (!IsAdmin)
        {
            return Forbid();
        }

        if (!TokenPattern().IsMatch(token) || !System.IO.File.Exists(ImportPath(token)))
        {
            Flash("Yüklenen dosya bulunamadı; yeniden yükle.", isError: true);
            return Redirect("/admin/kasa/ice-aktar");
        }

        if (islem != "aktar")
        {
            return await PreviewAsync(token, options);
        }

        OperationResultDto result;

        await using (var stream = new MemoryStream(await System.IO.File.ReadAllBytesAsync(ImportPath(token))))
        {
            result = await _excel.ImportAsync(stream, options, Actor);
        }

        if (!result.Succeeded)
        {
            AddModelErrors(result.Errors);
            return await PreviewAsync(token, options);
        }

        DeleteImport(token);
        Flash(result.Message!);
        return Redirect("/admin/kasa");
    }

    private async Task<IActionResult> PreviewAsync(string token, CashImportOptionsDto options)
    {
        CashImportPreviewDto preview;

        await using (var stream = new MemoryStream(await System.IO.File.ReadAllBytesAsync(ImportPath(token))))
        {
            preview = await _excel.PreviewAsync(stream, options);
        }

        var namePath = ImportPath(token) + ".name";

        return View("Import", new CashImportViewModel
        {
            Token = token,
            FileName = System.IO.File.Exists(namePath) ? await System.IO.File.ReadAllTextAsync(namePath) : null,
            Preview = preview,
            Options = options
        });
    }

    // ================= Yardımcılar =================

    /// <summary>Geçici yüklemeler: App_Data (depoya girmez).</summary>
    private string ImportFolder => Path.Combine(_environment.ContentRootPath, "App_Data", "cash-import");

    private string ImportPath(string token) => Path.Combine(ImportFolder, token + ".xlsx");

    private void DeleteImport(string token)
    {
        try
        {
            System.IO.File.Delete(ImportPath(token));
            System.IO.File.Delete(ImportPath(token) + ".name");
        }
        catch (IOException)
        {
            // geçici dosya; silinemezse sorun değil
        }
    }

    private decimal ReadAmount(CashEntryFormModel form)
    {
        if (!CashFormat.TryParseAmount(form.Amount, out var amount))
        {
            ModelState.AddModelError("Form.Amount", string.IsNullOrWhiteSpace(form.Amount)
                ? "Tutarı yaz."
                : "Tutarı anlaşılır yaz (örn. 85 ya da 1.250,50).");
        }

        return amount;
    }

    private static bool TryMoney(string? text, out decimal value, bool allowZero)
    {
        value = 0;

        if (allowZero && (text ?? "").Trim() is "0" or "0,00" or "0.00")
        {
            return true;
        }

        return CashFormat.TryParseAmount(text, out value);
    }

    private static bool TryPercent(string? text, out decimal value)
    {
        var s = (text ?? "").Replace("%", "").Replace(',', '.').Trim();
        return decimal.TryParse(s.Length == 0 ? "0" : s, NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out value) && value is >= 0 and <= 100;
    }

    /// <summary>Hızlı eklemede tarih: bugün dönemin içindeyse bugün, değilse dönemin son günü.</summary>
    private static DateTime DefaultDate(CashPeriodSummaryDto period)
    {
        var today = DateTime.Today;
        return today >= period.StartDate && today <= period.EndDate ? today : period.EndDate > today ? period.StartDate : period.EndDate;
    }

    private async Task<CashEntryEditViewModel> EntryModelAsync(int id, CashEntryDto entry, CashEntryFormModel form)
    {
        var settings = await _cash.GetSettingsAsync();
        var periods = await _cash.GetSummariesAsync(entry.Date, entry.Date, Actor);
        var period = periods.FirstOrDefault();

        return new CashEntryEditViewModel
        {
            Id = id,
            Entry = entry,
            Form = form,
            Categories = settings.Categories,
            PeriodId = period?.Id,
            CanEdit = Actor.CanWrite && (period is null || !period.IsClosed || IsAdmin)
        };
    }

    private async Task<CashSettingsViewModel> SettingsModelAsync(List<CashShareholderFormRow>? rows)
    {
        var settings = await _cash.GetSettingsAsync();
        rows ??= settings.Shareholders.Select(s => new CashShareholderFormRow
        {
            Name = s.Name,
            IncomePercent = (s.IncomeShare * 100).ToString("0.##", Turkish),
            TipPercent = (s.TipShare * 100).ToString("0.##", Turkish)
        }).ToList();

        // Yeni kişi eklemek için boş satırlar
        while (rows.Count < Math.Max(4, settings.Shareholders.Count + 2))
        {
            rows.Add(new CashShareholderFormRow());
        }

        return new CashSettingsViewModel
        {
            Settings = settings,
            DefaultCarryOver = CashFormat.Input(settings.DefaultCarryOver),
            Rows = rows
        };
    }

    [GeneratedRegex("^[a-f0-9]{32}$")]
    private static partial Regex TokenPattern();
}
