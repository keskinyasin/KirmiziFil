using System.Globalization;

namespace KirmiziFil.Web.Localization;

/// <summary>Görünüm modellerinde (Lang'i enjekte edemeyen yerlerde) seçili dile göre yazı ve tarih.</summary>
public static class SiteCulture
{
    /// <summary>Tarih ve ay/gün adları: "12 Aralık Cumartesi" ya da "12 December Saturday". Para birimi için kullanma.</summary>
    public static CultureInfo Dates => CultureInfo.CurrentUICulture.TwoLetterISOLanguageName == "en" ? Lang.English : Lang.Turkish;

    /// <summary>Para ve sayı: hep Türkçe (₺1.500).</summary>
    public static CultureInfo Money => Lang.Turkish;

    public static bool IsEnglish => CultureInfo.CurrentUICulture.TwoLetterISOLanguageName == "en";

    /// <summary>Türkçe metnin seçili dildeki karşılığı (Resources/en.json).</summary>
    public static string T(string turkish) => Lang.Shared?[turkish] ?? turkish;

    /// <summary>Biçimli: <c>SiteCulture.F("Son {0} yer", n)</c>.</summary>
    public static string F(string turkish, params object?[] args) => string.Format(Dates, T(turkish), args);
}
