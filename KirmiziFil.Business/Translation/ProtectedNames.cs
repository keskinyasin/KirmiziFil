using System.Net;
using System.Text.RegularExpressions;

namespace KirmiziFil.Business.Translation;

/// <summary>
/// Çevrilmeyecek adlar (marka, kişi, yer). DeepL'e gitmeden önce &lt;x&gt;…&lt;/x&gt; ile işaretlenir;
/// DeepL bu etiketin içini olduğu gibi bırakır (ignore_tags), dönüşte etiket kaldırılır.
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

    /// <summary>DeepL'den dönen metindeki işaretleri kaldırır.</summary>
    public static string Restore(string text, bool html)
    {
        var cleaned = MarkerPattern().Replace(text ?? "", "");
        return html ? cleaned : WebUtility.HtmlDecode(cleaned);
    }

    private static string Mark(string text) =>
        NamePattern.Replace(text, m => $"<{Tag}>{m.Value}</{Tag}>");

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

    [GeneratedRegex("</?x>")]
    private static partial Regex MarkerPattern();
}
