namespace KirmiziFil.Business.Translation;

/// <summary>
/// Kaydederken Türkçe ve İngilizceyi eşitler (sayfadaki otomatik çeviri yetişmeden kaydedilse de):
/// <list type="bullet">
/// <item>Türkçe değiştiyse ve İngilizce değişmediyse, ya da İngilizce boşsa: Türkçe → İngilizce.</item>
/// <item>İngilizce değiştiyse ve Türkçe değişmediyse: İngilizce → Türkçe (setTurkish verildiyse).</item>
/// </list>
/// İkisi birden değiştiyse ikisine de dokunulmaz. Çeviri servisi yoksa ya da hata verirse hiçbir şey değişmez.
/// </summary>
public sealed class EnglishSync
{
    private readonly List<(string Text, bool Html, bool ToTurkish, Action<string> Set)> _pending = new();

    /// <param name="oldTurkish">Kayıtlı Türkçe (yeni kayıtta null).</param>
    /// <param name="newTurkish">Formdan gelen Türkçe.</param>
    /// <param name="oldEnglish">Kayıtlı İngilizce (yeni kayıtta null).</param>
    /// <param name="newEnglish">Formdan gelen İngilizce.</param>
    /// <param name="setEnglish">Çeviri gelirse formdaki İngilizceyi değiştirir.</param>
    /// <param name="setTurkish">İngilizce değiştiyse formdaki Türkçeyi değiştirir (null: yalnız Türkçe → İngilizce).</param>
    public EnglishSync Add(string? oldTurkish, string? newTurkish, string? oldEnglish, string? newEnglish,
        Action<string> setEnglish, Action<string>? setTurkish = null, bool html = false)
    {
        var turkish = (newTurkish ?? "").Trim();
        var english = (newEnglish ?? "").Trim();
        var turkishChanged = Normalize(oldTurkish) != Normalize(newTurkish);
        var englishChanged = Normalize(oldEnglish) != Normalize(newEnglish);

        if (turkish.Length > 0 && (english.Length == 0 || (turkishChanged && !englishChanged)))
        {
            _pending.Add((turkish, html, false, setEnglish));
        }
        else if (setTurkish is not null && english.Length > 0 && englishChanged && !turkishChanged)
        {
            _pending.Add((english, html, true, setTurkish));
        }

        return this;
    }

    public async Task ApplyAsync(ITranslationService translation, CancellationToken cancellationToken = default)
    {
        if (_pending.Count == 0 || !translation.IsConfigured)
        {
            return;
        }

        foreach (var group in _pending.GroupBy(p => (p.Html, p.ToTurkish)))
        {
            var items = group.ToList();
            var texts = items.Select(p => p.Text).ToList();

            try
            {
                var result = group.Key.ToTurkish
                    ? await translation.ToTurkishAsync(texts, group.Key.Html, cancellationToken)
                    : await translation.ToEnglishAsync(texts, group.Key.Html, cancellationToken);

                if (!result.Succeeded)
                {
                    continue;
                }

                for (var i = 0; i < items.Count && i < result.Texts.Count; i++)
                {
                    if (!string.IsNullOrWhiteSpace(result.Texts[i]))
                    {
                        items[i].Set(result.Texts[i]);
                    }
                }
            }
            catch (Exception)
            {
                // Çeviri yapılamazsa kayıt yine yapılır; metinler olduğu gibi kalır
            }
        }
    }

    private static string Normalize(string? value) =>
        string.Join(" ", (value ?? "").Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries));
}
