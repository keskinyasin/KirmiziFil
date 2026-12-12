namespace KirmiziFil.Dto;

/// <summary>Admin panelindeki metin düzenleme listesinin bir satırı.</summary>
public class SiteContentItemDto
{
    public string Key { get; set; } = "";
    public string Group { get; set; } = "";
    public string Label { get; set; } = "";
    public string Value { get; set; } = "";
    public string DefaultValue { get; set; } = "";
    public bool Multiline { get; set; }

    /// <summary>Varsayılandan farklı bir değer kaydedilmiş mi?</summary>
    public bool IsCustomized { get; set; }

    /// <summary>İngilizce düzenlerken Türkçe metin (karşılaştırmak için); Türkçede boş.</summary>
    public string? Reference { get; set; }
}
