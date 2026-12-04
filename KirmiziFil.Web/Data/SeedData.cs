using KirmiziFil.Web.Entities;

namespace KirmiziFil.Web.Data;

public static class SeedData
{
    private static readonly DateTime SeedCreatedAt = new(2026, 12, 3);

    public static readonly Event[] Events =
    [
        new Event
        {
            Id = 1,
            Title = "Elektronik Onarım Atölyesi",
            Slug = "elektronik-onarim-atolyesi",
            Category = EventCategories.Repair,
            StartDate = new DateTime(2026, 12, 11, 14, 0, 0),
            IsPublished = true,
            CreatedAt = SeedCreatedAt
        },
        new Event
        {
            Id = 2,
            Title = "Dikiş Atölyesi",
            Slug = "dikis-atolyesi",
            Category = EventCategories.Workshop,
            StartDate = new DateTime(2026, 12, 19, 13, 0, 0),
            IsPublished = true,
            CreatedAt = SeedCreatedAt
        },
        new Event
        {
            Id = 3,
            Title = "Eski Mobilya Yenileme",
            Slug = "eski-mobilya-yenileme",
            Category = EventCategories.Repair,
            StartDate = new DateTime(2026, 12, 27, 14, 0, 0),
            IsPublished = true,
            CreatedAt = SeedCreatedAt
        },
        new Event
        {
            Id = 4,
            Title = "Kahve Demleme Atölyesi",
            Slug = "kahve-demleme-atolyesi",
            Category = EventCategories.Kafe,
            StartDate = new DateTime(2027, 1, 5, 15, 0, 0),
            IsPublished = true,
            CreatedAt = SeedCreatedAt
        },
        new Event
        {
            Id = 5,
            Title = "Bisiklet Tamir Günü",
            Slug = "bisiklet-tamir-gunu",
            Category = EventCategories.Repair,
            StartDate = new DateTime(2027, 1, 16, 11, 0, 0),
            IsPublished = true,
            CreatedAt = SeedCreatedAt
        },
        new Event
        {
            Id = 6,
            Title = "Küçük Ev Aletleri Onarımı",
            Slug = "kucuk-ev-aletleri-onarimi",
            Category = EventCategories.Repair,
            StartDate = new DateTime(2027, 1, 23, 14, 0, 0),
            IsPublished = true,
            CreatedAt = SeedCreatedAt
        }
    ];

    public static readonly BlogPost[] BlogPosts =
    [
        new BlogPost
        {
            Id = 1,
            Title = "Bozuk Tost Makinesi Neden Çöpe Gitmemeli?",
            Slug = "bozuk-tost-makinesi-neden-cope-gitmemeli",
            Summary = "Küçük ev aletlerinin çoğu basit bir sigorta ya da kablo arızası yüzünden atılıyor. Repair Cafe'de neler öğrendik?",
            Content = "Bu yazının içeriği yakında eklenecek.",
            Category = "Repair",
            Author = "Kırmızı Fil",
            PublishedAt = new DateTime(2026, 11, 20),
            IsPublished = true,
            CreatedAt = SeedCreatedAt
        },
        new BlogPost
        {
            Id = 2,
            Title = "İkinci El Alışverişte Dikkat Edilecek 5 Şey",
            Slug = "ikinci-el-alisveriste-dikkat-edilecek-5-sey",
            Summary = "İkinci el bir eşya alırken nelere bakmalı, nasıl pazarlık etmeli ve eşyaya nasıl yeni bir hayat vermeli?",
            Content = "Bu yazının içeriği yakında eklenecek.",
            Category = "İkinci El",
            Author = "Kırmızı Fil",
            PublishedAt = new DateTime(2026, 11, 27),
            IsPublished = true,
            CreatedAt = SeedCreatedAt
        },
        new BlogPost
        {
            Id = 3,
            Title = "Askıda Kahve: Bir Fincanla Başlayan Dayanışma",
            Slug = "askida-kahve-bir-fincanla-baslayan-dayanisma",
            Summary = "Kafemizdeki askıda kahve uygulaması nasıl çalışıyor ve sen de nasıl katkı verebilirsin?",
            Content = "Bu yazının içeriği yakında eklenecek.",
            Category = "Kafe",
            Author = "Kırmızı Fil",
            PublishedAt = new DateTime(2026, 12, 1),
            IsPublished = true,
            CreatedAt = SeedCreatedAt
        },
        new BlogPost
        {
            Id = 4,
            Title = "Bir Masa Lambasının İkinci Hayatı",
            Slug = "bir-masa-lambasinin-ikinci-hayati",
            Summary = "Annesinden kalan lambayı Repair Cafe'ye getiren Ayşe Hanım'ın hikâyesi: yeni bir kablo, bir duy ve bolca sabır.",
            Content = "Bu yazının içeriği yakında eklenecek.",
            Category = "Repair",
            Author = "Kırmızı Fil",
            PublishedAt = new DateTime(2026, 10, 30),
            IsPublished = true,
            CreatedAt = SeedCreatedAt
        }
    ];
}
