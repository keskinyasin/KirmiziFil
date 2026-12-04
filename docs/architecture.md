# Kırmızı Fil

## Proje Mimarisi

Kırmızı Fil; Repair Cafe, ikinci el market, workshop, topluluk, blog ve etkinlik yönetimini tek platform altında birleştiren modern bir Progressive Web App (PWA) olarak geliştirilmektedir.

Bu proje uzun yıllar geliştirilebilecek şekilde ölçeklenebilir tasarlanacaktır.

---

# Teknoloji

- ASP.NET Core MVC (.NET 10)
- SCSS (Sass)
- Vanilla JavaScript (ES6+)
- Progressive Web App (PWA)
- Responsive Design
- SEO Ready
- Accessibility (WCAG AA)

---

# Mimari

5 katmanlı yapı; her katman ayrı bir projedir.

| # | Proje | Sorumluluk | Referans verdiği projeler |
|---|-------|------------|---------------------------|
| 1 | KirmiziFil.Entities | Veritabanı modelleri, ortak enum'lar ve sabitler | — |
| 2 | KirmiziFil.DataAccess | AppDbContext, tablo ayarları, SeedData, Migrations, Repository'ler | Entities |
| 3 | KirmiziFil.Dto | Katmanlar arası veri taşıyan sınıflar (EventDto, WorkshopDto, RegistrationRequestDto…) | Entities (yalnızca enum'lar) |
| 4 | KirmiziFil.Business | Servisler (iş kuralları), Entity → DTO eşlemesi, DI kaydı (AddBusinessLayer) | DataAccess, Dto |
| 5 | KirmiziFil.Web | Controller, View, ViewModel, SCSS/JS | Business, Dto |

Akış

Controller → Service (Business) → Repository (DataAccess) → AppDbContext → Database

Veri dönüşü: Entity → DTO (Business) → ViewModel (Web) → View

Kurallar

- Web, DbContext'i ve repository'leri doğrudan kullanmaz; yalnızca servisleri çağırır.
- Servisler Web'e entity değil DTO döndürür.
- Web, Entities'ten yalnızca enum ve sabitleri kullanır (ParticipationType, EventCategories).
- Form modelleri (doğrulama kuralları) Web'de kalır; servise ToDto() ile DTO olarak gönderilir.

Migration komutları (Package Manager Console)

- Startup project: KirmiziFil.Web
- Default project: KirmiziFil.DataAccess

Future

- API
- Admin Panel
- Mobile App

---

# Tasarım Yaklaşımı

Component Based

Her arayüz tekrar kullanılabilir bileşenlerden oluşacaktır.

Örnek

Header

Hero

Button

Card

Event Card

Blog Card

Footer

Form Components

---

# Tasarım İlkeleri

Minimal

Modern

Vintage

Editoryal

Topluluk Odaklı

Doğal

Sürdürülebilir

---

# Performans

- Lazy Loading
- Image Optimization
- Minified CSS
- Minified JS
- Lighthouse 95+

---

# Responsive

Mobile First

Breakpoint

576px

768px

992px

1200px

1440px

---

# Progressive Web App

Manifest

Service Worker

Offline Cache

Push Notification

Installable

---

# SEO

Semantic HTML

Meta Tags

Open Graph

Twitter Card

Schema.org

XML Sitemap

Robots.txt

---

# Accessibility

Keyboard Navigation

ARIA Labels

Contrast Ratio

Screen Reader Support

---

# Çoklu Dil

Türkçe

English

---

# Kod Standartları

Clean Code

SOLID

Reusable Components

BEM Naming

SCSS Architecture

---

# Gelecek Modüller

Admin Panel

Marketplace

Notification Center

Chat

Donation System

Volunteer Management

CRM

Analytics

Dashboard
