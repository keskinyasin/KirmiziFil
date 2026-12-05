namespace KirmiziFil.Dto;

/// <summary>
/// Sayfalarda gösterilen düzenlenebilir metinler. Admin panelinde değiştirilmemiş
/// anahtarlar varsayılan metni döner; tanımsız bir anahtar "[anahtar]" olarak görünür,
/// böylece yazım hatası sayfada hemen fark edilir.
/// </summary>
public class SiteTextsDto
{
    private readonly IReadOnlyDictionary<string, string> _values;

    public SiteTextsDto(IReadOnlyDictionary<string, string> values)
    {
        _values = values;
    }

    public string this[string key] => _values.TryGetValue(key, out var value) ? value : $"[{key}]";

    /// <summary>Her satırı ayrı bir öğe olarak döner (etiket listeleri için). Boş satırlar atlanır.</summary>
    public IReadOnlyList<string> Lines(string key)
    {
        return this[key]
            .Split('\n', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries)
            .ToList();
    }

    /// <summary>Boş satırla ayrılmış blokları paragraf olarak döner.</summary>
    public IReadOnlyList<string> Paragraphs(string key)
    {
        return this[key]
            .Replace("\r\n", "\n")
            .Split("\n\n", StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries)
            .Select(p => string.Join(' ', p.Split('\n', StringSplitOptions.TrimEntries)))
            .ToList();
    }
}
