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

    public static readonly Workshop[] Workshops =
    [
        new Workshop
        {
            Id = 1,
            Title = "Kitap Kulübü: Aralık Buluşması",
            Slug = "kitap-kulubu-aralik-bulusmasi",
            Summary = "Ayın kitabını kahve eşliğinde birlikte konuşuyoruz. Kitabı bitirmemiş olsan da gel.",
            Description = "Bu atölyenin detaylı açıklaması yakında eklenecek.",
            Location = "Kırmızı Fil Kafe",
            Price = 0,
            Capacity = 20,
            IsPublished = true,
            CreatedAt = SeedCreatedAt
        },
        new Workshop
        {
            Id = 2,
            Title = "Söküklere Son: Temel Dikiş",
            Slug = "sokuklere-son-temel-dikis",
            Summary = "Düğme dikmekten paça kısaltmaya, günlük hayatta işine yarayacak temel dikiş teknikleri.",
            Description = "Bu atölyenin detaylı açıklaması yakında eklenecek.",
            Location = "Kırmızı Fil Atölye",
            Price = 150,
            Capacity = 10,
            IsPublished = true,
            CreatedAt = SeedCreatedAt
        },
        new Workshop
        {
            Id = 3,
            Title = "Film Gecesi: Onarım Üzerine",
            Slug = "film-gecesi-onarim-uzerine",
            Summary = "Tüketim ve onarım üzerine bir belgesel izliyor, ardından sohbet ediyoruz.",
            Description = "Bu atölyenin detaylı açıklaması yakında eklenecek.",
            Location = "Kırmızı Fil Kafe",
            Price = 0,
            Capacity = 30,
            IsPublished = true,
            CreatedAt = SeedCreatedAt
        },
        new Workshop
        {
            Id = 4,
            Title = "Seramiğe Giriş (4 Hafta)",
            Slug = "seramige-giris-4-hafta",
            Summary = "Dört hafta boyunca elde şekillendirme, tornaya giriş ve sırlama. Kendi kupanı yapıp evine götür.",
            Description = "Bu atölyenin detaylı açıklaması yakında eklenecek.",
            Location = "Kırmızı Fil Atölye",
            Price = 1200,
            Capacity = 8,
            IsPublished = true,
            CreatedAt = SeedCreatedAt
        },
        new Workshop
        {
            Id = 5,
            Title = "Ahşap Kaşık Oyma",
            Slug = "ahsap-kasik-oyma",
            Summary = "Bir parça ahşaptan, el aletleriyle kendi kaşığını oy. Malzemeler dahildir.",
            Description = "Bu atölyenin detaylı açıklaması yakında eklenecek.",
            Location = "Kırmızı Fil Atölye",
            Price = 400,
            Capacity = 6,
            IsPublished = true,
            CreatedAt = SeedCreatedAt
        }
    ];

    public static readonly WorkshopSession[] WorkshopSessions =
    [
        new WorkshopSession { Id = 1, WorkshopId = 1, StartDate = new DateTime(2026, 12, 17, 19, 0, 0), EndDate = new DateTime(2026, 12, 17, 21, 0, 0) },
        new WorkshopSession { Id = 2, WorkshopId = 2, StartDate = new DateTime(2026, 12, 19, 13, 0, 0), EndDate = new DateTime(2026, 12, 19, 16, 0, 0) },
        new WorkshopSession { Id = 3, WorkshopId = 3, StartDate = new DateTime(2026, 12, 20, 19, 30, 0), EndDate = new DateTime(2026, 12, 20, 22, 0, 0) },
        new WorkshopSession { Id = 4, WorkshopId = 4, StartDate = new DateTime(2027, 1, 9, 14, 0, 0), EndDate = new DateTime(2027, 1, 9, 17, 0, 0) },
        new WorkshopSession { Id = 5, WorkshopId = 4, StartDate = new DateTime(2027, 1, 16, 14, 0, 0), EndDate = new DateTime(2027, 1, 16, 17, 0, 0) },
        new WorkshopSession { Id = 6, WorkshopId = 4, StartDate = new DateTime(2027, 1, 23, 14, 0, 0), EndDate = new DateTime(2027, 1, 23, 17, 0, 0) },
        new WorkshopSession { Id = 7, WorkshopId = 4, StartDate = new DateTime(2027, 1, 30, 14, 0, 0), EndDate = new DateTime(2027, 1, 30, 17, 0, 0) },
        new WorkshopSession { Id = 8, WorkshopId = 5, StartDate = new DateTime(2027, 1, 10, 11, 0, 0), EndDate = new DateTime(2027, 1, 10, 15, 0, 0) }
    ];
}
