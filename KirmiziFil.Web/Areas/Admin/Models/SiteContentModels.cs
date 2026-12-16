using KirmiziFil.Dto;

namespace KirmiziFil.Web.Areas.Admin.Models;

public class SiteContentPageViewModel
{
    public List<SiteContentGroupTab> Groups { get; set; } = new();
    public string SelectedGroup { get; set; } = "";

    /// <summary>İngilizce metinler düzenleniyor.</summary>
    public bool English { get; set; }

    public string? Lang => English ? "en" : null;
    public List<SiteContentItemDto> Items { get; set; } = new();
}

/// <param name="CustomizedCount">Bu grupta varsayılandan farklı kaydedilmiş metin sayısı.</param>
public record SiteContentGroupTab(string Name, int CustomizedCount);

/// <summary>Formdan gelen tek bir metin.</summary>
public class SiteContentEditModel
{
    public const int MaxLength = 10000;

    /// <summary>
    /// Ara başlık ve liste destekleyen uzun metinler (manifesto, taahhütname, yasal metinler, üyelik bilgileri).
    /// Diğer metinlerde yalnızca kalın, italik ve bağlantı kullanılabilir.
    /// </summary>
    public static bool IsRichText(string key) =>
        key is "manifesto.text" or "volunteer.commitment.text" or "organizer.commitment.text" or "membership.amount" or "membership.payment"
        || (key.StartsWith("legal.") && key.EndsWith(".text"));

    public string Key { get; set; } = "";
    public string? Value { get; set; }
}
