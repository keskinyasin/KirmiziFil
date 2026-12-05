using KirmiziFil.Business.Content;
using KirmiziFil.DataAccess.Repositories;
using KirmiziFil.Dto;
using Microsoft.Extensions.Caching.Memory;

namespace KirmiziFil.Business.Services;

public class SiteContentService : ISiteContentService
{
    private const string CacheKey = "site-content:overrides";
    private static readonly TimeSpan CacheDuration = TimeSpan.FromMinutes(30);

    private readonly ISiteContentRepository _repository;
    private readonly IMemoryCache _cache;

    public SiteContentService(ISiteContentRepository repository, IMemoryCache cache)
    {
        _repository = repository;
        _cache = cache;
    }

    public async Task<SiteTextsDto> GetTextsAsync()
    {
        var overrides = await GetOverridesAsync();

        var values = SiteContentKeys.All.ToDictionary(
            d => d.Key,
            d => overrides.TryGetValue(d.Key, out var value) ? value : d.DefaultValue);

        return new SiteTextsDto(values);
    }

    public async Task<IReadOnlyList<SiteContentItemDto>> GetItemsAsync()
    {
        var overrides = await GetOverridesAsync();

        return SiteContentKeys.All
            .Select(d =>
            {
                var customized = overrides.TryGetValue(d.Key, out var value);

                return new SiteContentItemDto
                {
                    Key = d.Key,
                    Group = d.Group,
                    Label = d.Label,
                    Value = customized ? value! : d.DefaultValue,
                    DefaultValue = d.DefaultValue,
                    Multiline = d.Multiline,
                    IsCustomized = customized
                };
            })
            .ToList();
    }

    public async Task<bool> UpdateAsync(string key, string? value)
    {
        if (!SiteContentKeys.ByKey.TryGetValue(key, out var definition))
        {
            return false;
        }

        var normalized = (value ?? "").Replace("\r\n", "\n").Trim();

        if (normalized.Length == 0 || normalized == definition.DefaultValue)
        {
            await _repository.DeleteAsync(key);
        }
        else
        {
            await _repository.UpsertAsync(key, normalized);
        }

        _cache.Remove(CacheKey);
        return true;
    }

    /// <summary>Veritabanında kayıtlı (admin panelinde değiştirilmiş) metinler.</summary>
    private async Task<IReadOnlyDictionary<string, string>> GetOverridesAsync()
    {
        var overrides = await _cache.GetOrCreateAsync(CacheKey, async entry =>
        {
            entry.AbsoluteExpirationRelativeToNow = CacheDuration;

            var rows = await _repository.GetAllAsync();

            // Kayıttan kaldırılmış (artık tanımı olmayan) anahtarlar yok sayılır.
            return (IReadOnlyDictionary<string, string>)rows
                .Where(r => SiteContentKeys.ByKey.ContainsKey(r.Key))
                .ToDictionary(r => r.Key, r => r.Value);
        });

        return overrides ?? new Dictionary<string, string>();
    }
}
