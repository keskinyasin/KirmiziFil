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
    public const int MaxLength = 4000;

    public string Key { get; set; } = "";
    public string? Value { get; set; }
}
