using KirmiziFil.Dto;

namespace KirmiziFil.Web.Areas.Admin.Models;

public class ShareKitPageViewModel
{
    public ShareKitDto Kit { get; set; } = new();

    /// <summary>Düzenleme sayfasının adresi (geri dönüş için).</summary>
    public string EditUrl { get; set; } = "";

    /// <summary>Bu sayfanın adresi (Türkçe / English sekmeleri için).</summary>
    public string PageUrl { get; set; } = "";

    /// <summary>Sitenin alan adı, görselin altında yazar (örn. kirmizifil.com).</summary>
    public string Domain { get; set; } = "";

    public bool IsAdmin { get; set; }

    /// <summary>Görseldeki yazıları ve metinleri düzenleyebilir mi?</summary>
    public bool CanEdit { get; set; }

    /// <summary>İndirme, kopyalama ve paylaşım butonları açık mı?</summary>
    public bool CanPublish { get; set; }

    /// <summary>CanPublish false ise nedeni.</summary>
    public string? PublishBlockedReason { get; set; }
}
