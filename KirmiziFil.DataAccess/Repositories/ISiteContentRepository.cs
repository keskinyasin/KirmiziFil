using KirmiziFil.Entities;

namespace KirmiziFil.DataAccess.Repositories;

public interface ISiteContentRepository
{
    Task<List<SiteContent>> GetAllAsync();

    /// <summary>Anahtar varsa değerini günceller, yoksa ekler.</summary>
    Task UpsertAsync(string key, string value);

    /// <summary>Kaydı siler; metin varsayılanına döner.</summary>
    Task DeleteAsync(string key);
}
