using KirmiziFil.Dto;

namespace KirmiziFil.Web.Areas.Admin.Models;

/// <summary>İstatistik ekranındaki çubuklu sıralama listesi.</summary>
public class RankedListViewModel
{
    public string Title { get; set; } = "";
    public List<RankedItemDto> Items { get; set; } = new();

    /// <summary>true: tekil ziyaretçiye göre, false: toplam sayıya göre.</summary>
    public bool ByVisitors { get; set; }

    public bool ShowDetail { get; set; } = true;
    public string? Note { get; set; }
}
