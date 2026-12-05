using KirmiziFil.Entities;

namespace KirmiziFil.DataAccess;

public static class SeedData
{
    private static readonly DateTime SeedCreatedAt = new(2026, 12, 3);

    public static readonly Event[] Events =
    [
        new Event
        {
            Id = 1,
            Title = "Repair Cafe: Elektronik Onarım Günü",
            Slug = "repair-cafe-elektronik-onarim-gunu",
            Category = EventCategories.Repair,
            Summary = "Bozulan elektronik eşyanı getir, gönüllü tamircilerimizle birlikte onaralım. Kayıt için Repair sayfasındaki formu kullanabilirsin.",
            StartDate = new DateTime(2026, 12, 11, 14, 0, 0),
            EndDate = new DateTime(2026, 12, 11, 17, 0, 0),
            Location = "Kırmızı Fil Kafe",
            Price = 0,
            Participation = ParticipationType.None,
            IsPublished = true,
            CreatedAt = SeedCreatedAt
        },
        new Event
        {
            Id = 2,
            Title = "Dikiş ve Tamir Buluşması",
            Slug = "dikis-ve-tamir-bulusmasi",
            Category = EventCategories.Repair,
            Summary = "Söküğü olan, düğmesi kopmuş kıyafetlerini getir; birlikte onaralım, sohbet edelim, deneyimlerimizi paylaşalım.",
            StartDate = new DateTime(2026, 12, 26, 14, 0, 0),
            EndDate = new DateTime(2026, 12, 26, 17, 0, 0),
            Location = "Kırmızı Fil Kafe",
            Price = 0,
            Participation = ParticipationType.Rsvp,
            IsPublished = true,
            CreatedAt = SeedCreatedAt
        },
        new Event
        {
            Id = 3,
            Title = "Repair Cafe: Mobilya Yenileme Günü",
            Slug = "repair-cafe-mobilya-yenileme-gunu",
            Category = EventCategories.Repair,
            Summary = "Sallanan sandalyeni, çizilmiş sehpanı getir; gönüllülerimizle birlikte elden geçirelim.",
            StartDate = new DateTime(2026, 12, 27, 14, 0, 0),
            EndDate = new DateTime(2026, 12, 27, 17, 0, 0),
            Location = "Kırmızı Fil Atölye",
            Price = 0,
            Participation = ParticipationType.None,
            IsPublished = true,
            CreatedAt = SeedCreatedAt
        },
        new Event
        {
            Id = 4,
            Title = "Vegan Brunch",
            Slug = "vegan-brunch",
            Category = EventCategories.Kafe,
            Summary = "Mevsim ürünleriyle hazırlanan vegan brunch sofrasında buluşuyoruz. Yer sınırlı, kayıt gerekli.",
            StartDate = new DateTime(2027, 1, 3, 11, 0, 0),
            EndDate = new DateTime(2027, 1, 3, 14, 0, 0),
            Location = "Kırmızı Fil Kafe",
            Price = 350,
            Participation = ParticipationType.Registration,
            Capacity = 25,
            IsPublished = true,
            CreatedAt = SeedCreatedAt
        },
        new Event
        {
            Id = 5,
            Title = "Repair Cafe: Bisiklet Tamir Günü",
            Slug = "repair-cafe-bisiklet-tamir-gunu",
            Category = EventCategories.Repair,
            Summary = "Patlak lastik, gevşek fren, paslı zincir... Bisikletini getir, birlikte bakımını yapalım.",
            StartDate = new DateTime(2027, 1, 16, 11, 0, 0),
            EndDate = new DateTime(2027, 1, 16, 15, 0, 0),
            Location = "Kırmızı Fil Bahçe",
            Price = 0,
            Participation = ParticipationType.None,
            IsPublished = true,
            CreatedAt = SeedCreatedAt
        },
        new Event
        {
            Id = 6,
            Title = "Repair Cafe: Küçük Ev Aletleri",
            Slug = "repair-cafe-kucuk-ev-aletleri",
            Category = EventCategories.Repair,
            Summary = "Tost makinesi, saç kurutma makinesi, mikser... Çalışmayan küçük ev aletlerini birlikte onarıyoruz.",
            StartDate = new DateTime(2027, 1, 23, 14, 0, 0),
            EndDate = new DateTime(2027, 1, 23, 17, 0, 0),
            Location = "Kırmızı Fil Kafe",
            Price = 0,
            Participation = ParticipationType.None,
            IsPublished = true,
            CreatedAt = SeedCreatedAt
        },
        new Event
        {
            Id = 7,
            Title = "Kitap Kulübü: Aralık Buluşması",
            Slug = "kitap-kulubu-aralik-bulusmasi",
            Category = "Kitap Kulübü",
            Summary = "Ayın kitabını kahve eşliğinde birlikte konuşuyoruz. Kitabı bitirmemiş olsan da gel.",
            StartDate = new DateTime(2026, 12, 17, 19, 0, 0),
            EndDate = new DateTime(2026, 12, 17, 21, 0, 0),
            Location = "Kırmızı Fil Kafe",
            Price = 0,
            Participation = ParticipationType.Rsvp,
            IsPublished = true,
            CreatedAt = SeedCreatedAt
        },
        new Event
        {
            Id = 8,
            Title = "Film Gösterimi: Onarım Üzerine",
            Slug = "film-gosterimi-onarim-uzerine",
            Category = "Film",
            Summary = "Tüketim ve onarım üzerine bir belgesel izliyor, ardından sohbet ediyoruz.",
            StartDate = new DateTime(2026, 12, 20, 19, 30, 0),
            EndDate = new DateTime(2026, 12, 20, 22, 0, 0),
            Location = "Kırmızı Fil Kafe",
            Price = 0,
            Participation = ParticipationType.None,
            IsPublished = true,
            CreatedAt = SeedCreatedAt
        },
        new Event
        {
            Id = 9,
            Title = "Söyleşi: Döngüsel Ekonomi ve Mahalle",
            Slug = "soylesi-dongusel-ekonomi-ve-mahalle",
            Category = "Söyleşi",
            Summary = "Mahallede onarım, paylaşım ve yeniden kullanım nasıl yaygınlaşır? Konuklarımızla birlikte tartışıyoruz.",
            StartDate = new DateTime(2027, 1, 14, 19, 0, 0),
            EndDate = new DateTime(2027, 1, 14, 21, 0, 0),
            Location = "Kırmızı Fil Kafe",
            Price = 0,
            Participation = ParticipationType.Rsvp,
            IsPublished = true,
            CreatedAt = SeedCreatedAt
        },
        new Event
        {
            Id = 10,
            Title = "Takas Günü",
            Slug = "takas-gunu",
            Category = "Takas",
            Summary = "Kullanmadığın kıyafet, kitap ve eşyaları getir, ihtiyacın olanı al. Para yok, paylaşım var.",
            StartDate = new DateTime(2027, 1, 24, 12, 0, 0),
            EndDate = new DateTime(2027, 1, 24, 17, 0, 0),
            Location = "Kırmızı Fil Kafe",
            Price = 0,
            Participation = ParticipationType.None,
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
            Content = """
                <p>Repair Cafe'ye en sık gelen eşyaların başında <strong>tost makineleri</strong> geliyor. Çoğu zaman sahipleri cihazın "bittiğini" düşünüyor; oysa arızaların büyük kısmı birkaç liralık bir parçayla çözülüyor.</p>
                <h2>En sık karşılaştığımız arızalar</h2>
                <ul>
                <li><strong>Kopmuş ya da ezilmiş kablo:</strong> Fişe yakın kısımda kırılan kablo, cihazın hiç çalışmamasına neden olur.</li>
                <li><strong>Termal sigorta:</strong> Aşırı ısınmada kendini koruyan küçük bir parça; değiştirmesi kolaydır.</li>
                <li><strong>Gevşemiş bağlantılar:</strong> Isınıp soğumayla zamanla gevşeyen vidalar.</li>
                </ul>
                <h2>Neden önemli?</h2>
                <p>Bir tost makinesini onarmak, yenisini almaya göre hem cebinizi hem de doğayı korur. Elektronik atık, <em>en hızlı büyüyen</em> atık türlerinden biri.</p>
                <blockquote>Her onarılan eşya, çöpe gitmeyen bir hikâyedir.</blockquote>
                <p style="text-align: center;"><strong>Bir sonraki Repair Cafe'de görüşmek üzere!</strong></p>
                <p><small>Not: Elektrikli cihazları onarmadan önce mutlaka fişten çekin; gönüllülerimiz güvenlik kontrolünü birlikte yapar.</small></p>
                """,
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
            Content = """
                <p>İkinci el alışveriş, hem bütçe hem de gezegen için akıllıca bir tercih. Ama birkaç noktaya dikkat etmek, pişmanlığı önler.</p>
                <h2>1. Önce çalıştığını görün</h2>
                <p>Elektronik bir eşya alıyorsanız mutlaka <strong>çalışır hâlde</strong> görmek isteyin.</p>
                <h2>2. Parçaları eksiksiz mi?</h2>
                <p>Şarj aleti, kapak, vida gibi küçük parçalar sonradan bulunması en zor olanlardır.</p>
                <h2>3. Onarım payını hesaba katın</h2>
                <p>Küçük bir kusur pazarlıkta avantajdır; Repair Cafe'de birlikte giderebiliriz.</p>
                <h2>4. Malzemeye bakın</h2>
                <p>Masif ahşap bir mobilya, sunta bir mobilyadan çok daha uzun ömürlüdür ve yenilenebilir.</p>
                <h2>5. Hikâyesini sorun</h2>
                <p><em>Eşyanın nereden geldiğini bilmek</em>, ona ikinci bir hayat verirken bağ kurmayı da kolaylaştırır.</p>
                """,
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
            Content = """
                <p>Askıda kahve, Napoli'den dünyaya yayılmış bir dayanışma geleneği: Bir kahve içerken bir tane de "askıya" bırakırsınız; ihtiyacı olan biri gelip onu içer.</p>
                <h2>Kırmızı Fil'de nasıl işliyor?</h2>
                <ol>
                <li>Kasada <strong>askıda kahve</strong> için ödeme yaparsınız.</li>
                <li>Askıdaki kahve sayısı panoya işlenir.</li>
                <li>İhtiyacı olan herkes, soru sorulmadan kahvesini alabilir.</li>
                </ol>
                <blockquote>Bir fincan kahve küçük bir şey; ama paylaşıldığında bir mahalleyi ısıtabilir.</blockquote>
                <p>Kahvenin yanında <em>askıda kitap</em> ve <em>askıda yemek</em> uygulamalarımızı da yakında başlatıyoruz.</p>
                """,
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
            Content = """
                <p>Ayşe Hanım, annesinden kalan masa lambasını bir kasım akşamı Repair Cafe'ye getirdi. Lamba yıllardır yanmıyordu ama atmaya da kıyamamıştı.</p>
                <h2>Ne bulduk?</h2>
                <p>Gönüllümüz Mehmet ile lambayı birlikte açtıklarında sorunun <strong>eskimiş bir kablo</strong> ve <strong>çatlamış bir duy</strong> olduğunu gördüler. Toplam parça maliyeti bir kahve parasından azdı.</p>
                <blockquote>"Annemin masasında yanan ışığı yeniden görmek, sanki onu biraz geri getirdi."</blockquote>
                <h2>Birlikte onarmak</h2>
                <p>Ayşe Hanım kabloyu kendisi bağladı; artık bir sonraki arızada ne yapacağını biliyor. Repair Cafe'nin amacı da tam olarak bu: <em>onarımı birlikte öğrenmek.</em></p>
                <p style="text-align: right;"><small>Fotoğraflar, Ayşe Hanım'ın izniyle yakında eklenecektir.</small></p>
                """,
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
            Title = "Fanzin Hazırlama Atölyesi",
            Slug = "fanzin-hazirlama-atolyesi",
            Summary = "Kes, yapıştır, yaz, çoğalt! Kendi fanzinini baştan sona hazırlıyoruz; malzemeler bizden.",
            Description = "Bu atölyenin detaylı açıklaması yakında eklenecek.",
            Location = "Kırmızı Fil Atölye",
            Price = 100,
            Capacity = 12,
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
            Title = "Vegan Peynir Yapım Atölyesi",
            Slug = "vegan-peynir-yapim-atolyesi",
            Summary = "Kaju ve fermantasyonla evde vegan peynir yapmayı öğreniyoruz; yaptığın peyniri evine götürüyorsun.",
            Description = "Bu atölyenin detaylı açıklaması yakında eklenecek.",
            Location = "Kırmızı Fil Kafe",
            Price = 350,
            Capacity = 10,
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
        },
        new Workshop
        {
            Id = 6,
            Title = "Linol Baskı Atölyesi",
            Slug = "linol-baski-atolyesi",
            Summary = "Linol kalıbını oy, mürekkeple, kendi baskılarını çıkar. Başlangıç seviyesine uygundur.",
            Description = "Bu atölyenin detaylı açıklaması yakında eklenecek.",
            Location = "Kırmızı Fil Atölye",
            Price = 300,
            Capacity = 10,
            IsPublished = true,
            CreatedAt = SeedCreatedAt
        }
    ];

    public static readonly WorkshopSession[] WorkshopSessions =
    [
        new WorkshopSession { Id = 1, WorkshopId = 1, StartDate = new DateTime(2026, 12, 16, 19, 0, 0), EndDate = new DateTime(2026, 12, 16, 21, 30, 0) },
        new WorkshopSession { Id = 2, WorkshopId = 2, StartDate = new DateTime(2026, 12, 19, 13, 0, 0), EndDate = new DateTime(2026, 12, 19, 16, 0, 0) },
        new WorkshopSession { Id = 3, WorkshopId = 3, StartDate = new DateTime(2026, 12, 20, 13, 0, 0), EndDate = new DateTime(2026, 12, 20, 16, 0, 0) },
        new WorkshopSession { Id = 4, WorkshopId = 4, StartDate = new DateTime(2027, 1, 9, 14, 0, 0), EndDate = new DateTime(2027, 1, 9, 17, 0, 0) },
        new WorkshopSession { Id = 5, WorkshopId = 4, StartDate = new DateTime(2027, 1, 16, 14, 0, 0), EndDate = new DateTime(2027, 1, 16, 17, 0, 0) },
        new WorkshopSession { Id = 6, WorkshopId = 4, StartDate = new DateTime(2027, 1, 23, 14, 0, 0), EndDate = new DateTime(2027, 1, 23, 17, 0, 0) },
        new WorkshopSession { Id = 7, WorkshopId = 4, StartDate = new DateTime(2027, 1, 30, 14, 0, 0), EndDate = new DateTime(2027, 1, 30, 17, 0, 0) },
        new WorkshopSession { Id = 8, WorkshopId = 5, StartDate = new DateTime(2027, 1, 10, 11, 0, 0), EndDate = new DateTime(2027, 1, 10, 15, 0, 0) },
        new WorkshopSession { Id = 9, WorkshopId = 6, StartDate = new DateTime(2027, 1, 17, 14, 0, 0), EndDate = new DateTime(2027, 1, 17, 17, 0, 0) }
    ];
}
