using System.Globalization;

namespace KirmiziFil.Dto;

/// <summary>
/// Fiyatlar her yerde aynı biçimde: "3.900 TL" (küsurat yok; site İngilizce olsa da Türk lirası biçimi).
/// Kasa bu biçimi kullanmaz (gerçek harcamalarda kuruş olabilir).
/// </summary>
public static class MoneyFormat
{
    private static readonly CultureInfo Turkish = new("tr-TR");

    /// <summary>Örn. 3900 → "3.900 TL".</summary>
    public static string Tl(decimal amount) =>
        Math.Round(amount, 0, MidpointRounding.AwayFromZero).ToString("#,##0", Turkish) + " TL";

    /// <summary>null → null.</summary>
    public static string? Tl(decimal? amount) => amount is decimal value ? Tl(value) : null;

    /// <summary>Formdaki kutu için küsuratsız sayı, örn. "3900" (null → "").</summary>
    public static string Input(decimal? amount) =>
        amount is decimal value ? Math.Round(value, 0, MidpointRounding.AwayFromZero).ToString("0", CultureInfo.InvariantCulture) : "";

    /// <summary>Kayıtta küsuratı atar (en yakın tam liraya yuvarlar).</summary>
    public static decimal Whole(decimal amount) => Math.Round(amount, 0, MidpointRounding.AwayFromZero);

    public static decimal? Whole(decimal? amount) => amount is decimal value ? Whole(value) : null;
}
