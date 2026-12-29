# Kırmızı Fil

> **In English:** Kırmızı Fil is the website and admin panel of a real community workshop space in Türkiye. Visitors sign up for workshops, courses and events, request repairs, browse second-hand items and write for the blog. The team runs registrations, payments, the cash book, meetings and content from the panel. Built with ASP.NET Core MVC (.NET 10), EF Core and SQL Server in five layers.

Kırmızı Fil atölye mekânının web sitesi ve yönetim paneli. Onarım kültürünü, ikinci el kullanımını ve topluluk dayanışmasını bir araya getiren mekânın günlük işleri buradan yürür.

**Durum:** Geliştirme sürüyor, yayına hazırlanıyor.

<!-- Ekran görüntüleri: docs/images altına eklenecek -->

## Sitede neler var?

- **Atölye, kurs ve etkinlikler:** Kayıtsız, "katılacağım" bildirimli ya da kontenjanlı katılım. Kontenjan dolunca bekleme listesi.
- **Program takvimi:** Telefon ve bilgisayar takvimine eklenebilir.
- **Kayıtlarım:** Ziyaretçi e-postasına gelen kodla kayıtlarını görür ve iptal eder.
- **Tamir başvurusu, ikinci el vitrini ve bağış formu**
- **Blog:** Yazılar, bülten aboneliği ve okurdan yazı gönderimi.
- **Gönüllülük, üyelik, dilek ve öneriler**
- **Vegan menü:** Mekânda QR kodla açılır.
- **Site içi arama, Türkçe ve İngilizce arayüz**
- **PWA:** Telefona yüklenir, bildirim gönderir.

## Panelde neler var?

- **Roller ve izinler:** Yönetici ve Editör. Editörün göreceği bölümler tek tek seçilir.
- **İçerik onayı:** Editörün hazırladığı içerik yönetici onayından sonra yayınlanır.
- **Kayıtlar:** Yoklama, rezervasyon ücreti takibi, elle kayıt, dışa aktarma. Süresi içinde ödenmeyen kayıt kendiliğinden iptal olur.
- **Kurslar:** Ders yoklaması ve katılım belgesi.
- **Kasa:** Gelir ve gider, dönem kapatma, içe aktarma, istatistik ve Google E-Tablolar'a aktarma.
- **Toplantılar:** Notlar, kararlar, şablonlar ve hatırlatmalar.
- **Paylaşım:** Etkinlik bilgilerinden sosyal medya görseli ve metni.
- **Site metinleri ve görselleri:** Kod değiştirmeden düzenlenir.
- **İstatistikler:** Site içinde tutulan sayfa görüntüleme ve tıklama sayıları.

## Öne çıkan teknik kararlar

- **Kontenjan yarışı:** Kayıtlar `Serializable` transaction içinde eklenir. Son yere aynı anda başvuran iki kişi birden kabul edilmez.
- **Arka plan işleri:** Ödeme süresi, hatırlatma ve e-tablo aktarımı `BackgroundService` ile çalışır.
- **Güvenli geliştirme ayarı:** Geliştirmede e-posta gönderilmez, `App_Data/emails` klasörüne yazılır.
- **Demo modu:** `Demo:Enabled` açıkken site örnek içerikle dolar ve her gece sıfırlanır.

## Teknolojiler

ASP.NET Core MVC (.NET 10), Entity Framework Core, SQL Server, ASP.NET Core Identity, SCSS, Vanilla JavaScript, Web Push

## Mimari

| Proje | Görevi |
| --- | --- |
| `KirmiziFil.Entities` | Varlık sınıfları |
| `KirmiziFil.DataAccess` | `DbContext`, repository'ler, migration'lar |
| `KirmiziFil.Dto` | Katmanlar arasında taşınan veriler |
| `KirmiziFil.Business` | İş kuralları, bildirimler, arka plan işleri |
| `KirmiziFil.Web` | Site, yönetim paneli, PWA dosyaları |

Ayrıntılar: [mimari](docs/architecture.md), [kod standartları](docs/coding-standards.md), [git akışı](docs/git-workflow.md)

## Kurulum

Gerekenler: .NET 10 SDK, SQL Server LocalDB, Node.js.

1. Visual Studio ile `KirmiziFil.slnx` dosyasını aç, `KirmiziFil.Web` projesini başlangıç projesi yap.
2. Package Manager Console'da **Default project: `KirmiziFil.DataAccess`** seçip veritabanını oluştur:

   ```powershell
   Update-Database
   ```

   Bağlantı dizesi `appsettings.json` içindedir. Varsayılan sunucu `(localdb)\MSSQLLocalDB`, veritabanı `KirmiziFilDb`.
3. Stilleri proje kökünde derle. Geliştirirken `npm run watch` değişiklikleri izler.

   ```powershell
   npm install
   npm run build
   ```

4. İlk yönetici için `KirmiziFil.Web` > sağ tık > **Manage User Secrets**. Şifre depoya girmez:

   ```json
   {
     "AdminSeed": {
       "Email": "ornek@example.com",
       "Password": "enAz8karakter1",
       "DisplayName": "Ad Soyad"
     }
   }
   ```

   Hiç kullanıcı yoksa uygulama açılırken bu hesap **Yönetici** olarak oluşturulur.
5. F5 ile çalıştır. Panel: `/admin`

DeepL çevirisi ve Google E-Tablolar isteğe bağlıdır, anahtarları da User Secrets'a yazılır (`DeepL:ApiKey`, `GoogleSheets`).

## Bilinen eksikler

- Otomatik test yok
- Ödeme havale/EFT ile alınır ve panelden elle işaretlenir, kartla ödeme yok
- Kasa aktarımı tek yönlü: e-tabloda yapılan değişiklik siteye dönmez

---

© 2026 Kırmızı Fil
