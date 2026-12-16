using KirmiziFil.Business.Services;
using KirmiziFil.Dto;
using KirmiziFil.Entities;
using KirmiziFil.Web.Areas.Admin.Models;
using KirmiziFil.Web.Services;
using Microsoft.AspNetCore.Mvc;

namespace KirmiziFil.Web.Areas.Admin.Controllers;

/// <summary>İkinci el: vitrin ürünleri ve bağış başvuruları ("İkinci el" izni; başvurular kişisel veri içerir).</summary>
[RequirePermission(EditorPermissions.SecondHand)]
[Route("admin/ikinci-el")]
public class SecondHandAdminController : AdminControllerBase
{
    private readonly ISecondHandService _secondHand;
    private readonly ImageStorage _images;

    public SecondHandAdminController(ISecondHandService secondHand, ImageStorage images)
    {
        _secondHand = secondHand;
        _images = images;
    }

    // ================= Ürünler =================

    [HttpGet("")]
    public async Task<IActionResult> Index(SecondHandStatus? durum)
    {
        var all = await _secondHand.GetAllAsync();
        var donations = await _secondHand.CountDonationsAsync();

        return View(new SecondHandListViewModel
        {
            Status = durum,
            Items = durum is SecondHandStatus s
                ? all.Where(i => i.Status == s).ToList()
                : all.Where(i => i.Status is SecondHandStatus.Available or SecondHandStatus.Reserved).ToList(),
            Counts = all.GroupBy(i => i.Status).ToDictionary(g => g.Key, g => g.Count()),
            NewDonations = donations.GetValueOrDefault(DonationStatus.New)
        });
    }

    [HttpGet("urun/yeni")]
    public async Task<IActionResult> New()
    {
        return View("Item", await ItemModelAsync(null, new SecondHandItemFormModel()));
    }

    [HttpGet("urun/{id:int}")]
    public async Task<IActionResult> Item(int id)
    {
        var item = await _secondHand.GetAsync(id);

        if (item is null)
        {
            return NotFound();
        }

        var model = await ItemModelAsync(id, SecondHandItemFormModel.FromDto(item));
        model.CreatedAt = item.CreatedAt;
        model.SoldAt = item.SoldAt;
        return View(model);
    }

    [HttpPost("urun/yeni")]
    public Task<IActionResult> New([Bind(Prefix = "Form")] SecondHandItemFormModel form) => Save(null, form);

    [HttpPost("urun/{id:int}")]
    public Task<IActionResult> Item(int id, [Bind(Prefix = "Form")] SecondHandItemFormModel form) => Save(id, form);

    private async Task<IActionResult> Save(int? id, SecondHandItemFormModel form)
    {
        decimal? price = null;

        if (!string.IsNullOrWhiteSpace(form.Price))
        {
            if (CashFormat.TryParseAmount(form.Price, out var value))
            {
                price = value;
            }
            else
            {
                ModelState.AddModelError("Form.Price", "Fiyatı anlaşılır yaz (örn. 250 ya da 1.250,50) ya da boş bırak.");
            }
        }

        if (ModelState.IsValid)
        {
            var result = await _secondHand.SaveAsync(id, form.ToDto(price), CurrentUserId);

            if (result.Succeeded)
            {
                Flash(result.Message!);
                return Redirect($"/admin/ikinci-el#urun-{result.Id}");
            }

            AddModelErrors(result.Errors);
        }

        return View("Item", await ItemModelAsync(id, form));
    }

    [HttpPost("urun/{id:int}/durum")]
    public async Task<IActionResult> SetStatus(int id, SecondHandStatus durum, string? donus)
    {
        var result = await _secondHand.SetStatusAsync(id, durum);
        Flash(result.Succeeded ? result.Message! : string.Join(" ", result.Errors), !result.Succeeded);
        return Redirect(Url.IsLocalUrl(donus) ? donus! : $"/admin/ikinci-el#urun-{id}");
    }

    [HttpPost("urun/{id:int}/sil")]
    public async Task<IActionResult> Delete(int id)
    {
        var result = await _secondHand.DeleteAsync(id);
        Flash(result.Succeeded ? result.Message! : string.Join(" ", result.Errors), !result.Succeeded);
        return Redirect("/admin/ikinci-el");
    }

    private async Task<SecondHandItemEditViewModel> ItemModelAsync(int? id, SecondHandItemFormModel form) => new()
    {
        Id = id,
        Form = form,
        Categories = await _secondHand.GetCategoriesAsync(),
        Conditions = _secondHand.Conditions
    };

    // ================= Bağış başvuruları =================

    [HttpGet("bagislar")]
    public async Task<IActionResult> Donations(DonationStatus? durum)
    {
        return View(new DonationListViewModel
        {
            Status = durum,
            Items = durum is DonationStatus s
                ? await _secondHand.GetDonationsAsync(s)
                : (await _secondHand.GetDonationsAsync(null)).Where(d => d.Status is DonationStatus.New or DonationStatus.Contacted).ToList(),
            Counts = await _secondHand.CountDonationsAsync()
        });
    }

    [HttpGet("bagislar/{id:int}")]
    public async Task<IActionResult> Donation(int id)
    {
        var donation = await _secondHand.GetDonationAsync(id);
        return donation is null ? NotFound() : View(donation);
    }

    [HttpPost("bagislar/{id:int}")]
    public async Task<IActionResult> Donation(int id, DonationStatus status, string? adminNote)
    {
        var result = await _secondHand.UpdateDonationAsync(id, status, adminNote);
        Flash(result.Succeeded ? result.Message! : string.Join(" ", result.Errors), !result.Succeeded);
        return Redirect($"/admin/ikinci-el/bagislar/{id}");
    }

    [HttpPost("bagislar/{id:int}/sil")]
    public async Task<IActionResult> DeleteDonation(int id)
    {
        var (result, photo) = await _secondHand.DeleteDonationAsync(id);

        if (result.Succeeded && _images.PrivatePath(photo) is { } file && System.IO.File.Exists(file))
        {
            try
            {
                System.IO.File.Delete(file);
            }
            catch (IOException)
            {
                // fotoğraf silinemezse kayıt yine silinmiş olur
            }
        }

        Flash(result.Succeeded ? result.Message! : string.Join(" ", result.Errors), !result.Succeeded);
        return Redirect("/admin/ikinci-el/bagislar");
    }

    /// <summary>Bağış fotoğrafı: herkese açık klasörde değil, yalnızca yetkili panel kullanıcısına gösterilir.</summary>
    [HttpGet("bagislar/{id:int}/foto")]
    public async Task<IActionResult> DonationPhoto(int id)
    {
        var donation = await _secondHand.GetDonationAsync(id);
        var file = _images.PrivatePath(donation?.PhotoPath);

        if (file is null || !System.IO.File.Exists(file))
        {
            return NotFound();
        }

        var type = Path.GetExtension(file).ToLowerInvariant() switch
        {
            ".png" => "image/png",
            ".webp" => "image/webp",
            _ => "image/jpeg"
        };

        Response.Headers.CacheControl = "private, no-store";
        return PhysicalFile(file, type);
    }
}
