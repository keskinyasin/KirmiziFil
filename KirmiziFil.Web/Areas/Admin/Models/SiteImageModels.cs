using KirmiziFil.Dto;

namespace KirmiziFil.Web.Areas.Admin.Models;

public class SiteImagesPageViewModel
{
    public required IReadOnlyList<SiteImageSlotViewModel> Slots { get; init; }
}

public class SiteImageSlotViewModel
{
    public required SiteImageDefinition Definition { get; init; }

    /// <summary>Şu an sitede kullanılan görsel (null: görsel yok ya da yerleşik fil çizimi).</summary>
    public string? Url { get; init; }

    public bool IsCustom { get; init; }
}
