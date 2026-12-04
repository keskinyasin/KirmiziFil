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

Presentation Layer

- ASP.NET Core MVC

Business Layer

- Services

Data Layer

- Repository Pattern
- Entity Framework Core + SQL Server

Akış

Controller → Service → Repository → AppDbContext → Database

Klasörler (KirmiziFil.Web)

- Entities: veritabanı modelleri (BaseEntity, Event, BlogPost)
- Data: AppDbContext, tablo ayarları (Configurations), SeedData
- Repositories: veri erişimi
- Services: iş kuralları
- ViewModels: view'a giden modeller (entity'ler view'a gönderilmez)
- Migrations: EF Core migration dosyaları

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
