# Kırmızı Fil

Kırmızı Fil; onarım kültürünü, döngüsel ekonomiyi, ikinci el kullanımını, topluluk dayanışmasını ve sosyal girişimciliği bir araya getiren modern bir dijital platformdur.

Bu proje; Repair Cafe, Workshop, 2. El Market, Kafe, Blog, Etkinlikler ve Topluluk modüllerinden oluşan ölçeklenebilir bir ASP.NET Core MVC uygulamasıdır.

---

## Vizyon

Kırmızı Fil'i yalnızca bir web sitesi değil;

- topluluk platformu,
- etkinlik yönetim sistemi,
- ikinci el pazaryeri,
- içerik yönetim sistemi,
- Progressive Web App (PWA)

olarak geliştirmek.

---

## Teknolojiler

- ASP.NET Core MVC (.NET 10)
- Entity Framework Core + SQL Server
- 5 katmanlı mimari (Entities, DataAccess, Dto, Business, Web)
- SCSS (Sass)
- Vanilla JavaScript
- Progressive Web App (PWA)
- Responsive Design
- SEO Ready
- Accessibility (WCAG)
- Git & GitHub

---

## Yol Haritası

- [x] ASP.NET Core MVC kurulumu
- [x] Git altyapısı
- [x] Design System
- [x] Component Library
- [x] Home Page
- [x] Veri Katmanı (EF Core)
- [ ] Repair
- [ ] Workshop
- [ ] Events
- [ ] Blog
- [ ] Community
- [ ] Market
- [ ] Admin Panel
- [ ] PWA
- [ ] Çoklu Dil

---

## Geliştirme Ortamı

1. Visual Studio ile `KirmiziFil.slnx` dosyasını açın.
2. `KirmiziFil.Web` projesini başlangıç projesi yapın (sağ tık → Set as Startup Project). Package Manager Console'da **Default project: `KirmiziFil.DataAccess`** seçip veritabanını oluşturun:

   ```powershell
   Update-Database
   ```

   Bağlantı dizesi `appsettings.json` içindedir (varsayılan: `(localdb)\MSSQLLocalDB`, veritabanı `KirmiziFilDb`).
3. Stiller için proje kökünde `npm install`, ardından `npm run build` (ya da geliştirirken `npm run watch`). Site `style.css`, yönetim paneli `admin.css` kullanır; ikisi de bu komutla derlenir.
4. İlk yönetici hesabı için `KirmiziFil.Web` projesine sağ tık → **Manage User Secrets** ve şunu ekleyin (şifre depoya girmez):

   ```json
   {
     "AdminSeed": {
       "Email": "ornek@kirmizifil.com",
       "Password": "enAz8karakter1",
       "DisplayName": "Ad Soyad"
     }
   }
   ```

   Uygulama açılırken hiç kullanıcı yoksa bu hesap **Yönetici** rolüyle oluşturulur. Panel: `/admin`.
5. F5 ile çalıştırın.

---

© 2026 Kırmızı Fil