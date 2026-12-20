namespace KirmiziFil.Web.Areas.Admin.Models;

/// <summary>Formdaki bir İngilizce alan: neyin karşılığı (SourceId: Türkçe alanın id'si) ve nasıl gösterileceği.</summary>
public sealed record EnglishField(string Name, string Label, string SourceId, string? Value, int MaxLength, int Rows = 0, string? Placeholder = null)
{
    public bool Multiline => Rows > 0;

    /// <summary>"Form.English.Title" → "Form_English_Title"</summary>
    public string Id => Name.Replace('.', '_').Replace('[', '_').Replace(']', '_');
}

/// <summary>
/// Listeden seçilen bir alanın İngilizcesi (yalnızca gösterilir): SelectId Türkçe listenin id'si,
/// Map seçenek değeri → İngilizce ad (örn. "Beginner" → "Beginner").
/// </summary>
public sealed record EnglishChoice(string Label, string SelectId, IReadOnlyDictionary<string, string> Map, string? Current, string Hint);

/// <summary>Formun "English" bölümü (_EnglishFields): alanlar ve "Türkçeden çevir" düğmesi.</summary>
public sealed class EnglishFieldsViewModel
{
    public List<EnglishField> Fields { get; init; } = new();

    /// <summary>Başlığın İngilizcesi yazılmış mı (bölüm açık gelir, "Hazır" görünür).</summary>
    public bool HasEnglish => Fields.Count > 0 && !string.IsNullOrWhiteSpace(Fields[0].Value);

    /// <summary>Bölümün altındaki ek açıklama (örn. ders konularının İngilizcesi programda).</summary>
    public string? Note { get; init; }

    /// <summary>
    /// Listeden seçilen alanların İngilizcesi (örn. seviye): elle yazılmaz, Türkçe seçime göre kendiliğinden gösterilir.
    /// </summary>
    public List<EnglishChoice> Choices { get; init; } = new();

    /// <summary>Blog: İngilizce içerik editörü (Quill, #editor-en). Değer temizlenmiş HTML; null ise editör yok.</summary>
    public string? RichContentHtml { get; init; }

    public bool HasRichContent { get; init; }
}
