using System.Globalization;

namespace KirmiziFil.Web.Localization;

/// <summary>Görünüm modellerinde tarih yazarken seçili dilin kültürü (Lang'i enjekte edemeyen yerler için).</summary>
public static class SiteCulture
{
    /// <summary>Tarih ve ay/gün adları: "12 Aralık Cumartesi" ya da "12 December Saturday". Para birimi için kullanma (₺ kalsın).</summary>
    public static CultureInfo Dates => CultureInfo.CurrentUICulture.TwoLetterISOLanguageName == "en" ? Lang.English : Lang.Turkish;
}
