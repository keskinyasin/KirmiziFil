using System.Globalization;
using System.Net;
using System.Text;
using System.Text.RegularExpressions;
using KirmiziFil.Dto;

namespace KirmiziFil.Business.Search;

/// <summary>
/// Türkçe harflere ve büyük/küçük harfe duyarsız arama için metin yardımcıları.
/// Normalize karakter karakter çalışır (uzunluk değişmez), böylece eşleşen yer asıl metinde de bulunur.
/// </summary>
public static partial class SearchText
{
    private static readonly CultureInfo Turkish = new("tr-TR");

    private static readonly string[] Suffixes =
    [
        "lerinden", "larindan", "lerinde", "larinda", "lerini", "larini", "lerine", "larina", "lerin", "larin",
        "leri", "lari", "ler", "lar", "sinde", "sinda", "sini", "sina", "nin", "nun", "dan", "den", "tan", "ten",
        "da", "de", "ta", "te", "si", "su", "yi", "yu", "ye", "ya", "in", "un", "i", "u", "e", "a"
    ];

    private static readonly HashSet<string> StopWords = ["ve", "ile", "bir", "icin", "mi", "mu", "ne", "da", "de", "the", "and"];

    public static char Fold(char c)
    {
        c = char.ToLower(c, Turkish);

        return c switch
        {
            'ç' => 'c',
            'ğ' => 'g',
            'ı' => 'i',
            'ö' => 'o',
            'ş' => 's',
            'ü' => 'u',
            'â' => 'a',
            'î' => 'i',
            'û' => 'u',
            'é' or 'è' or 'ê' => 'e',
            _ => char.IsLetterOrDigit(c) ? c : ' '
        };
    }

    /// <summary>Aynı uzunlukta, küçük harf ve Türkçe harfsiz metin ("Çay Ocağı!" → "cay ocagi ").</summary>
    public static string Normalize(string? text)
    {
        if (string.IsNullOrEmpty(text))
        {
            return "";
        }

        var chars = new char[text.Length];

        for (var i = 0; i < text.Length; i++)
        {
            chars[i] = Fold(text[i]);
        }

        return new string(chars);
    }

    /// <summary>Aranacak kelimeler (tekrarsız; birden çok kelimede "ve", "ile" gibiler atlanır).</summary>
    public static List<string> Tokens(string? query)
    {
        var tokens = Normalize(query).Split(' ', StringSplitOptions.RemoveEmptyEntries).Distinct().Take(8).ToList();
        var filtered = tokens.Where(t => !StopWords.Contains(t)).ToList();
        return filtered.Count > 0 ? filtered : tokens;
    }

    /// <summary>Kelimenin kökü için denenecek biçimler: "atolyeleri" → "atolye"; "seramigi" → "seramig", "seramik".</summary>
    public static List<string> Variants(string token)
    {
        var variants = new List<string>();

        if (token.Length < 5)
        {
            return variants;
        }

        var stem = token;

        foreach (var suffix in Suffixes)
        {
            if (stem.EndsWith(suffix, StringComparison.Ordinal) && stem.Length - suffix.Length >= 4)
            {
                stem = stem[..^suffix.Length];
                break;
            }
        }

        if (stem != token)
        {
            variants.Add(stem);
        }

        // Ünsüz yumuşaması: kitabı → kitap, rengi → renk, kanadı → kanat
        var last = stem[^1];
        var hard = last switch { 'g' => 'k', 'b' => 'p', 'd' => 't', _ => '\0' };

        if (hard != '\0')
        {
            variants.Add(stem[..^1] + hard);
        }

        return variants;
    }

    /// <summary>HTML etiketlerini atıp düz metin yapar.</summary>
    public static string StripHtml(string? html)
    {
        if (string.IsNullOrWhiteSpace(html))
        {
            return "";
        }

        var text = TagRegex().Replace(html, " ");
        text = WebUtility.HtmlDecode(text);
        return SpaceRegex().Replace(text, " ").Trim();
    }

    /// <summary>Metni, eşleşen kelimeler vurgulanacak şekilde parçalara böler.</summary>
    public static List<TextPart> Highlight(string text, IReadOnlyList<string> needles)
    {
        var parts = new List<TextPart>();

        if (string.IsNullOrEmpty(text))
        {
            return parts;
        }

        var normalized = Normalize(text);
        var marks = new bool[text.Length];

        foreach (var needle in needles.Where(n => n.Length > 0))
        {
            var index = 0;

            while ((index = normalized.IndexOf(needle, index, StringComparison.Ordinal)) >= 0)
            {
                for (var i = index; i < index + needle.Length; i++) marks[i] = true;
                index += needle.Length;
            }
        }

        var sb = new StringBuilder();
        var current = marks[0];

        for (var i = 0; i < text.Length; i++)
        {
            if (marks[i] != current)
            {
                parts.Add(new TextPart(sb.ToString(), current));
                sb.Clear();
                current = marks[i];
            }

            sb.Append(text[i]);
        }

        parts.Add(new TextPart(sb.ToString(), current));
        return parts;
    }

    /// <summary>Metinden, ilk eşleşmenin çevresindeki kısa bölüm (eşleşme yoksa baştan).</summary>
    public static string Excerpt(string text, IReadOnlyList<string> needles, int length = 180)
    {
        if (text.Length <= length)
        {
            return text;
        }

        var normalized = Normalize(text);
        var first = needles
            .Select(n => normalized.IndexOf(n, StringComparison.Ordinal))
            .Where(i => i >= 0)
            .DefaultIfEmpty(0)
            .Min();

        var start = Math.Max(0, first - length / 3);

        // Kelime ortasından başlamasın
        if (start > 0)
        {
            var space = text.IndexOf(' ', start);
            start = space >= 0 && space < first ? space + 1 : start;
        }

        var end = Math.Min(text.Length, start + length);

        if (end < text.Length)
        {
            var space = text.LastIndexOf(' ', end);
            end = space > start + length / 2 ? space : end;
        }

        return (start > 0 ? "…" : "") + text[start..end].Trim() + (end < text.Length ? "…" : "");
    }

    /// <summary>Kayıt için okunur terim: küçük harf, tek boşluk, en fazla 100 karakter.</summary>
    public static string ForLog(string query)
    {
        var text = SpaceRegex().Replace(query.Trim().ToLower(Turkish), " ");
        return text.Length > 100 ? text[..100] : text;
    }

    [GeneratedRegex("<[^>]+>")]
    private static partial Regex TagRegex();

    [GeneratedRegex(@"\s+")]
    private static partial Regex SpaceRegex();
}
