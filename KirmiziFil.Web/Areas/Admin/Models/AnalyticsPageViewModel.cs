using KirmiziFil.Dto;

namespace KirmiziFil.Web.Areas.Admin.Models;

public class AnalyticsPageViewModel
{
    public AnalyticsReportDto Traffic { get; set; } = new();
    public ActivityStatsDto Stats { get; set; } = new();

    /// <summary>Sitede aranan kelimeler.</summary>
    public SearchStatsDto Searches { get; set; } = new();

    /// <summary>"genel", "etkinlikler", "topluluk" ya da "trafik".</summary>
    public string Section { get; set; } = "genel";

    public static readonly (string Key, string Name)[] Sections =
    [
        ("genel", "Genel"),
        ("etkinlikler", "Etkinlikler ve kayıtlar"),
        ("topluluk", "Topluluk"),
        ("trafik", "Site trafiği")
    ];
}

/// <summary>Halka grafikte bir dilim.</summary>
public record DonutSlice(string Label, int Value, string Color);

/// <summary>Halka grafik: dilimler, ortadaki büyük değer ve altındaki açıklama.</summary>
public record DonutChart(IReadOnlyList<DonutSlice> Slices, string Center, string CenterLabel);

/// <summary>Yatay çubuk listesinde bir satır.</summary>
public record BarRow(string Label, int Value, string? Color = null, string? Url = null);
