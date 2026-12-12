using System.Globalization;
using System.Text.Json;

namespace KirmiziFil.Web.Localization;

/// <summary>
/// Sitedeki sabit yazıların çevirisi. Görünümlerde <c>@L["Atölyeler"]</c>: Türkçe metin anahtardır;
/// dil İngilizceyse Resources/en.json'daki karşılığı döner, karşılığı yoksa Türkçesi görünür.
/// Dil, sitedeki TR/EN düğmesiyle seçilir (çerez); panel her zaman Türkçedir.
/// </summary>
public sealed class Lang
{
    public static readonly CultureInfo Turkish = new("tr-TR");
    public static readonly CultureInfo English = new("en-GB");

    private readonly IReadOnlyDictionary<string, string> _english;

    public Lang(IWebHostEnvironment environment, ILogger<Lang> logger)
    {
        var path = Path.Combine(environment.ContentRootPath, "Resources", "en.json");

        try
        {
            _english = File.Exists(path)
                ? JsonSerializer.Deserialize<Dictionary<string, string>>(File.ReadAllText(path)) ?? new()
                : new Dictionary<string, string>();
        }
        catch (JsonException ex)
        {
            logger.LogError(ex, "Resources/en.json okunamadı; site Türkçe gösterilecek.");
            _english = new Dictionary<string, string>();
        }
    }

    public bool IsEnglish => CultureInfo.CurrentUICulture.TwoLetterISOLanguageName == "en";

    /// <summary>"tr" ya da "en" (html lang, bağlantılar).</summary>
    public string Code => IsEnglish ? "en" : "tr";

    /// <summary>Tarih ve ay adları için kültür ("12 Aralık" / "12 December").</summary>
    public CultureInfo Culture => IsEnglish ? English : Turkish;

    public string this[string turkish] =>
        IsEnglish && _english.TryGetValue(turkish, out var english) && english.Length > 0 ? english : turkish;

    /// <summary>Biçimli metin: <c>L.F("{0} sonuç", n)</c>.</summary>
    public string F(string turkish, params object?[] args) => string.Format(Culture, this[turkish], args);

    /// <summary>Tarihi seçili dilde yazar: <c>L.Date(d, "d MMMM yyyy")</c>.</summary>
    public string Date(DateTime value, string format) => value.ToString(format, Culture);
}
