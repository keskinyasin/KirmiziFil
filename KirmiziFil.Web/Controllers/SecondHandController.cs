using System.Globalization;
using System.Text.RegularExpressions;
using KirmiziFil.Business.Services;
using KirmiziFil.Dto;
using KirmiziFil.Entities;
using KirmiziFil.Web.Localization;
using KirmiziFil.Web.Services;
using KirmiziFil.Web.ViewModels;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace KirmiziFil.Web.Controllers;

/// <summary>İkinci El sayfası (/ikinci-el): tanıtım, vitrin (WhatsApp'tan ayırtma), takas günleri ve bağış formu.</summary>
[Route("ikinci-el")]
public partial class SecondHandController : Controller
{
    private const string SuccessKey = "DonationSucceeded";
    private const string FormFragment = "bagis";
    private const int SwapEventCount = 4;

    private readonly ISecondHandService _secondHand;
    private readonly IEventService _events;
    private readonly ISiteContentService _siteContent;
    private readonly ImageStorage _images;

    public SecondHandController(ISecondHandService secondHand, IEventService events, ISiteContentService siteContent, ImageStorage images)
    {
        _secondHand = secondHand;
        _events = events;
        _siteContent = siteContent;
        _images = images;
    }

    [HttpGet("")]
    public async Task<IActionResult> Index(string? kategori)
    {
        var vm = await BuildAsync(new SecondHandDonationFormModel(), kategori);
        vm.SubmitSucceeded = TempData[SuccessKey] is true;
        return View(vm);
    }

    [HttpPost("bagis")]
    [ValidateAntiForgeryToken]
    [RequestSizeLimit(ImageStorage.MaxBytes + 256 * 1024)]
    public async Task<IActionResult> Donate([Bind(Prefix = "Form")] SecondHandDonationFormModel form, IFormFile? photo)
    {
        // Gizli alan doluysa büyük olasılıkla bot: kaydetmeden başarılı gibi davran
        if (!string.IsNullOrEmpty(form.Website))
        {
            TempData[SuccessKey] = true;
            return Redirect("/ikinci-el#" + FormFragment);
        }

        if (string.IsNullOrWhiteSpace(form.Phone) && string.IsNullOrWhiteSpace(form.Email))
        {
            ModelState.AddModelError("Form.Phone", SiteCulture.T("Sana ulaşabilmemiz için telefon ya da e-posta yaz."));
        }

        if (!string.IsNullOrEmpty(form.ItemKind) && !_secondHand.DonationKinds.Contains(form.ItemKind))
        {
            ModelState.AddModelError("Form.ItemKind", SiteCulture.T("Lütfen listeden bir tür seç."));
        }

        string? photoPath = null;

        if (ModelState.IsValid && photo is { Length: > 0 })
        {
            var (path, error) = await _images.SavePrivateAsync(photo, "bagis");

            if (error is not null)
            {
                ModelState.AddModelError("photo", SiteCulture.T(error));
            }

            photoPath = path;
        }

        if (!ModelState.IsValid)
        {
            return View("Index", await BuildAsync(form, null));
        }

        await _secondHand.CreateDonationAsync(form.ToDto(photoPath));

        TempData[SuccessKey] = true;
        return Redirect("/ikinci-el#" + FormFragment);
    }

    private async Task<SecondHandPageViewModel> BuildAsync(SecondHandDonationFormModel form, string? category)
    {
        var texts = await _siteContent.GetTextsAsync();
        var items = await _secondHand.GetVisibleAsync();
        var phone = WhatsAppNumber(texts["secondhand.whatsapp"]);
        var site = $"{Request.Scheme}://{Request.Host}";

        var selected = items.Any(i => i.Category == category) ? category : null;
        var shown = selected is null ? items : items.Where(i => i.Category == selected).ToList();

        // Takas ve ikinci el pazarı etkinlikleri, tarih sırasıyla
        var swaps = (await _events.GetUpcomingEventsAsync(SwapEventCount, EventCategories.Swap))
            .Concat(await _events.GetUpcomingEventsAsync(SwapEventCount, EventCategories.SecondHand))
            .GroupBy(e => e.Id).Select(g => g.First())
            .OrderBy(e => e.StartDate)
            .Take(SwapEventCount)
            .ToList();

        return new SecondHandPageViewModel
        {
            Hero = new PageHeroViewModel
            {
                Eyebrow = texts["secondhand.hero.eyebrow"],
                Title = texts["secondhand.hero.title"],
                Description = texts["secondhand.hero.description"],
                Color = "green",
                PrimaryButtonText = SiteCulture.T("Vitrine Göz At"),
                PrimaryButtonUrl = "#vitrin",
                SecondaryButtonText = SiteCulture.T("Bağışla"),
                SecondaryButtonUrl = "#" + FormFragment
            },
            Items = shown.Select(i => ToCard(i, phone, site)).ToList(),
            Categories = items.GroupBy(i => i.Category).Select(g => (g.Key, g.Count())).OrderBy(c => c.Key).ToList(),
            SelectedCategory = selected,
            TotalCount = items.Count,
            CanReserve = phone is not null,
            SwapEvents = new EventsViewModel
            {
                Title = texts["secondhand.swap.title"],
                EmptyMessage = SiteCulture.T("Şu an planlanmış bir takas günü yok. Yenileri eklenince burada göreceksin."),
                AllEventsUrl = "/etkinlikler",
                Events = swaps.Select(EventItem.FromDto).ToList()
            },
            Form = form,
            KindOptions = _secondHand.DonationKinds.Select(k => new SelectListItem(SiteCulture.T(k), k)).ToList()
        };
    }

    private static SecondHandCard ToCard(SecondHandItemDto item, string? phone, string site)
    {
        var price = item.Price is decimal p
            ? p.ToString(p % 1 == 0 ? "C0" : "C2", SiteCulture.Money)
            : SiteCulture.T("Fiyat için sor");

        string? reserve = null;

        if (phone is not null && item.Status != SecondHandStatus.Sold)
        {
            var details = string.Join(", ", new[] { item.Size, price }.Where(x => !string.IsNullOrWhiteSpace(x)));
            var message = SiteCulture.F("Merhaba, sitedeki “{0}” ({1}) için yazıyorum. Hâlâ duruyor mu? Ayırtmak istiyorum.", item.Title, details)
                + "\n" + site + "/ikinci-el#urun-" + item.Id;
            reserve = $"https://wa.me/{phone}?text={Uri.EscapeDataString(message)}";
        }

        return new SecondHandCard
        {
            Id = item.Id,
            Title = item.Title,
            Description = item.Description,
            Category = item.Category,
            Size = item.Size,
            Condition = item.Condition,
            PriceText = price,
            Status = item.Status,
            Cover = CoverImageViewModel.From(item.ImageUrl, item.ImageContain, item.ImageFocus, item.Title),
            IsTurkishOnly = item.IsTurkishOnly,
            ReserveUrl = reserve
        };
    }

    /// <summary>"0532 000 00 00", "+90 532…", "532…" → "90532…"; geçersizse null.</summary>
    internal static string? WhatsAppNumber(string? text)
    {
        var digits = NonDigits().Replace(text ?? "", "");

        if (digits.StartsWith("00"))
        {
            digits = digits[2..];
        }

        if (digits.Length == 11 && digits.StartsWith('0'))
        {
            digits = "90" + digits[1..];
        }
        else if (digits.Length == 10 && digits.StartsWith('5'))
        {
            digits = "90" + digits;
        }

        return digits.Length is >= 11 and <= 15 ? digits : null;
    }

    [GeneratedRegex(@"\D")]
    private static partial Regex NonDigits();
}
