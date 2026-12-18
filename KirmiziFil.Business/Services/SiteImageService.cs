using KirmiziFil.Business.Content;
using KirmiziFil.DataAccess.Repositories;
using KirmiziFil.Dto;
using Microsoft.Extensions.Caching.Memory;

namespace KirmiziFil.Business.Services;

/// <summary>Panelden değiştirilen site görselleri (önbellekli).</summary>
public interface ISiteImageService
{
    Task<SiteImagesDto> GetAsync();

    /// <summary>Bilinmeyen anahtar için false.</summary>
    Task<bool> SetAsync(string key, string url);

    /// <summary>Varsayılana döner; silinen adresi döner (yoksa null).</summary>
    Task<string?> ResetAsync(string key);
}

public class SiteImageService : ISiteImageService
{
    private const string CacheKey = "site-images";

    private static readonly IReadOnlyDictionary<string, string?> Defaults =
        SiteImageKeys.All.ToDictionary(d => d.Key, d => d.DefaultUrl);

    private readonly ISiteImageRepository _repository;
    private readonly IMemoryCache _cache;

    public SiteImageService(ISiteImageRepository repository, IMemoryCache cache)
    {
        _repository = repository;
        _cache = cache;
    }

    public async Task<SiteImagesDto> GetAsync()
    {
        var custom = await _cache.GetOrCreateAsync(CacheKey, async entry =>
        {
            entry.AbsoluteExpirationRelativeToNow = TimeSpan.FromHours(6);
            return await _repository.GetAllAsync();
        }) ?? new Dictionary<string, string>();

        return new SiteImagesDto(custom, Defaults);
    }

    public async Task<bool> SetAsync(string key, string url)
    {
        if (SiteImageKeys.Find(key) is null || string.IsNullOrWhiteSpace(url) || url.Length > 300)
        {
            return false;
        }

        await _repository.SetAsync(key, url);
        _cache.Remove(CacheKey);
        return true;
    }

    public async Task<string?> ResetAsync(string key)
    {
        var removed = await _repository.RemoveAsync(key);
        _cache.Remove(CacheKey);
        return removed;
    }
}
