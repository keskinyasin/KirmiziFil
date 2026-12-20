using System.Globalization;
using KirmiziFil.Business.Content;
using KirmiziFil.DataAccess.Repositories;
using KirmiziFil.Dto;
using Microsoft.Extensions.Caching.Memory;

namespace KirmiziFil.Business.Services;

public class SiteContentService : ISiteContentService
{
    private const string CacheKey = "site-content:overrides";

    /// <summary>İngilizce metinler veritabanında anahtarın sonuna bu ekle saklanır: "home.hero.line1:en".</summary>
    private const string EnglishSuffix = ":en";

    private static readonly TimeSpan CacheDuration = TimeSpan.FromMinutes(30);

    private readonly ISiteContentRepository _repository;
    private readonly IMemoryCache _cache;

    public SiteContentService(ISiteContentRepository repository, IMemoryCache cache)
    {
        _repository = repository;
        _cache = cache;
    }

    /// <summary>İstek İngilizce mi? (Dil, sitedeki TR/EN düğmesiyle seçilir; panel hep Türkçedir.)</summary>
    private static bool IsEnglish => CultureInfo.CurrentUICulture.TwoLetterISOLanguageName == "en";

    public async Task<SiteTextsDto> GetTextsAsync()
    {
        var overrides = await GetOverridesAsync();
        var english = IsEnglish;

        var values = SiteContentKeys.All.ToDictionary(d => d.Key, d =>
        {
            var turkish = overrides.TryGetValue(d.Key, out var value) ? value : d.DefaultValue;

            if (!english)
            {
                return turkish;
            }

            if (overrides.TryGetValue(d.Key + EnglishSuffix, out var englishValue))
            {
                return englishValue;
            }

            return SiteContentKeysEn.Defaults.TryGetValue(d.Key, out var englishDefault) ? englishDefault : turkish;
        });

        return new SiteTextsDto(values);
    }

    public async Task<(string Turkish, string English)> GetBothAsync(string key)
    {
        var turkish = (await GetItemsAsync()).FirstOrDefault(i => i.Key == key)?.Value ?? "";
        var english = (await GetItemsAsync(english: true)).FirstOrDefault(i => i.Key == key)?.Value;
        return (turkish, string.IsNullOrWhiteSpace(english) ? turkish : english);
    }

    public async Task<IReadOnlyList<SiteContentItemDto>> GetItemsAsync(bool english = false)
    {
        var overrides = await GetOverridesAsync();

        return SiteContentKeys.All
            .Select(d =>
            {
                var turkishCustomized = overrides.TryGetValue(d.Key, out var turkishValue);
                var turkish = turkishCustomized ? turkishValue! : d.DefaultValue;

                if (!english)
                {
                    return new SiteContentItemDto
                    {
                        Key = d.Key,
                        Group = d.Group,
                        Label = d.Label,
                        Value = turkish,
                        DefaultValue = d.DefaultValue,
                        Multiline = d.Multiline,
                        IsCustomized = turkishCustomized
                    };
                }

                var englishDefault = SiteContentKeysEn.Defaults.GetValueOrDefault(d.Key) ?? "";
                var customized = overrides.TryGetValue(d.Key + EnglishSuffix, out var value);

                return new SiteContentItemDto
                {
                    Key = d.Key,
                    Group = d.Group,
                    Label = d.Label,
                    Value = customized ? value! : englishDefault,
                    DefaultValue = englishDefault,
                    Multiline = d.Multiline,
                    IsCustomized = customized,
                    Reference = turkish
                };
            })
            .ToList();
    }

    public async Task<bool> UpdateAsync(string key, string? value, bool english = false)
    {
        if (!SiteContentKeys.ByKey.TryGetValue(key, out var definition))
        {
            return false;
        }

        var normalized = (value ?? "").Replace("\r\n", "\n").Trim();
        var defaultValue = english ? SiteContentKeysEn.Defaults.GetValueOrDefault(key) ?? "" : definition.DefaultValue;
        var storeKey = english ? key + EnglishSuffix : key;

        if (normalized.Length == 0 || normalized == defaultValue)
        {
            await _repository.DeleteAsync(storeKey);
        }
        else
        {
            await _repository.UpsertAsync(storeKey, normalized);
        }

        _cache.Remove(CacheKey);
        return true;
    }

    /// <summary>Veritabanında kayıtlı (admin panelinde değiştirilmiş) metinler; İngilizceler ":en" ekiyle.</summary>
    private async Task<IReadOnlyDictionary<string, string>> GetOverridesAsync()
    {
        var overrides = await _cache.GetOrCreateAsync(CacheKey, async entry =>
        {
            entry.AbsoluteExpirationRelativeToNow = CacheDuration;

            var rows = await _repository.GetAllAsync();

            // Kayıttan kaldırılmış (artık tanımı olmayan) anahtarlar yok sayılır.
            return (IReadOnlyDictionary<string, string>)rows
                .Where(r => SiteContentKeys.ByKey.ContainsKey(BaseKey(r.Key)))
                .ToDictionary(r => r.Key, r => r.Value);
        });

        return overrides ?? new Dictionary<string, string>();
    }

    private static string BaseKey(string key) =>
        key.EndsWith(EnglishSuffix, StringComparison.Ordinal) ? key[..^EnglishSuffix.Length] : key;
}
