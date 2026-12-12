namespace KirmiziFil.Entities;

/// <summary>Sitede yapılan bir arama (kişisel veri tutulmaz). CreatedAt arama zamanıdır.</summary>
public class SearchLog : BaseEntity
{
    /// <summary>Küçük harf, sadeleştirilmiş arama: "seramik atölyesi".</summary>
    public string Term { get; set; } = "";

    public int ResultCount { get; set; }
}
