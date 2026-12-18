using System.Net;
using System.Text.RegularExpressions;

namespace KirmiziFil.Business.Translation;

/// <summary>
/// Çevrilmeyecek adlar (marka, kişi, yer). DeepL'e ad hiç gönderilmez: yerine içi boş bir işaret
/// (&lt;x n="0"/&gt;) gider, dönüşte işaret listedeki ada çevrilir. Böylece DeepL adı değiştiremez
/// (eskiden etiketin içinde metin olarak gidiyordu ve "Kırmızı Fil" bazen "Kırmızı Fill" oluyordu).
/// Yeni bir ad eklemek için listeye yazman yeterli.
/// </summary>
public static partial class ProtectedNames
{
    /// <summary>Çevrilmesin istenen adlar. Büyük/küçük harf ve aradaki boşluk farkı önemsizdir.</summary>
    public static readonly IReadOnlyList<string> All =
    [
        "Kırmızı Fil"
    ];

    public const string Tag = "x";

    private static readonly Regex NamePattern = BuildPattern();

    /// <summary>Metindeki adları işaretler. html true ise yalnızca etiket dışındaki yazıya dokunur.</summary>
    public static string Protect(string text, bool html)
    {
        if (string.IsNullOrEmpty(text))
        {
            return text;
        }

        if (!html)
        {
            // Düz metin XML olarak gönderilir: önce özel karakterler kaçırılır
            var escaped = text.Replace("&", "&amp;").Replace("<", "&lt;").Replace(">", "&gt;");
            return Mark(escaped);
        }

        // HTML: etiketlerin (ör. alt="Kırmızı Fil") içine dokunma, yalnızca yazı kısmını işaretle
        return string.Concat(HtmlTagPattern().Split(text)
            .Select(part => part.StartsWith('<') ? part : Mark(part)));
    }

    /// <summary>DeepL'den dönen metindeki işaretleri adlara geri çevirir.</summary>
    public static string Restore(string text, bool html)
    {
        var restored = MarkerPattern().Replace(text ?? "", m =>
            int.TryParse(m.Groups[1].Value, out var i) && i >= 0 && i < All.Count
                ? (html ? WebUtility.HtmlEncode(All[i]) : All[i])
                : "");

        // Eski biçimde (içi dolu) etiket kalmışsa yalnızca etiketi kaldır
        restored = LegacyMarkerPattern().Replace(restored, "");

        return html ? restored : WebUtility.HtmlDecode(restored);
    }

    private static string Mark(string text) =>
        NamePattern.Replace(text, m => $"<{Tag} n=\"{IndexOf(m.Value)}\"/>");

    /// <summary>Eşleşen metnin listedeki sırası (büyük/küçük harf ve boşluk farkı önemsiz).</summary>
    private static int IndexOf(string matched)
    {
        static string Key(string s) => Regex.Replace(s, @"\s+", " ").Trim()
            .Replace('İ', 'i').Replace('I', 'ı').ToLowerInvariant();

        var key = Key(matched);

        for (var i = 0; i < All.Count; i++)
        {
            if (Key(All[i]) == key)
            {
                return i;
            }
        }

        return 0;
    }

    private static Regex BuildPattern()
    {
        // Türkçe ı/I, i/İ eşleşmesi kültürden bağımsız olsun diye harf harf sınıf kurulur
        static string Letter(char c) => char.ToLowerInvariant(c) switch
        {
            'ı' or 'i' => "[ıIiİ]",
            ' ' => @"\s+",
            var l when char.IsLetter(l) => "[" + Regex.Escape(l.ToString()) + Regex.Escape(char.ToUpperInvariant(l).ToString()) + "]",
            _ => Regex.Escape(c.ToString())
        };

        var names = All.OrderByDescending(n => n.Length).Select(n => string.Concat(n.Select(Letter)));
        return new Regex(@"(?<![\p{L}\p{N}])(?:" + string.Join("|", names) + @")(?![\p{L}\p{N}])", RegexOptions.Compiled);
    }

    [GeneratedRegex("(<[^>]*>)")]
    private static partial Regex HtmlTagPattern();

    /// <summary>&lt;x n="0"/&gt;, &lt;x n="0" /&gt; ya da &lt;x n="0"&gt;&lt;/x&gt;</summary>
    [GeneratedRegex(@"<x\s+n\s*=\s*[""']?(\d+)[""']?\s*(?:/>|>\s*</x>)")]
    private static partial Regex MarkerPattern();

    [GeneratedRegex("</?x>")]
    private static partial Regex LegacyMarkerPattern();
}
