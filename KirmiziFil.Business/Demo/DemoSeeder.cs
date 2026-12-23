using System.Reflection;
using KirmiziFil.Business.Notifications;
using KirmiziFil.DataAccess;
using KirmiziFil.Entities;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Options;

namespace KirmiziFil.Business.Demo;

/// <summary>
/// Demo site verileri: her şeyi siler ve örnek içerikle doldurur (atölye, kurs, etkinlik, blog, menü, ikinci el, kasa,
/// birkaç kayıt ve başvuru). Tarihler bugüne göre kaydırılır; kişiler uydurmadır (e-postalar example.com).
/// Yalnızca DemoOptions.Enabled iken çalışır.
/// </summary>
public sealed class DemoSeeder
{
    /// <summary>Örnek içerikteki tarihler bu haftaya göre yazıldı; bugüne kadar geçen hafta sayısı kadar ileri kaydırılır.</summary>
    private static readonly DateTime SampleWeek = new(2026, 12, 14);

    private readonly AppDbContext _db;
    private readonly UserManager<AppUser> _users;
    private readonly DemoOptions _options;
    private readonly EmailOptions _email;
    private readonly IHostEnvironment _environment;

    public DemoSeeder(AppDbContext db, UserManager<AppUser> users, IOptions<DemoOptions> options, IOptions<EmailOptions> email,
        IHostEnvironment environment)
    {
        _db = db;
        _users = users;
        _options = options.Value;
        _email = email.Value;
        _environment = environment;
    }

    /// <summary>
    /// Demo hesabı yoksa (ilk açılış ya da boş veritabanı) ya da son sıfırlamanın üzerinden bir günden fazla geçtiyse sıfırlar.
    /// Ücretsiz sunucuda site gece uykudayken saatli sıfırlama kaçabilir; uyanınca burada yakalanır.
    /// Demo hesabı her sıfırlamada yeniden oluşturulduğu için oluşturulma zamanı son sıfırlama zamanıdır.
    /// </summary>
    public async Task EnsureAsync(CancellationToken ct = default)
    {
        if (!_options.Enabled)
        {
            return;
        }

        var admin = await _users.FindByEmailAsync(_options.AdminEmail);

        if (admin is null || admin.CreatedAt < DateTime.Now.AddDays(-1))
        {
            await ResetAsync(ct);
        }
    }

    public async Task ResetAsync(CancellationToken ct = default)
    {
        if (!_options.Enabled)
        {
            throw new InvalidOperationException("Demo modu kapalıyken veriler sıfırlanamaz.");
        }

        // Güvenlik: gerçek veritabanını yanlışlıkla silmemek için yalnızca boş ya da daha önce demo olarak kurulmuş veritabanı sıfırlanır
        var demoAdminExists = await _users.FindByEmailAsync(_options.AdminEmail) is not null;

        if (!demoAdminExists && await _users.Users.AnyAsync(ct))
        {
            throw new InvalidOperationException(
                "Bu veritabanında demo dışı kullanıcılar var. Demo modu yalnızca boş, ayrı bir veritabanında açılır; gerçek veriler silinmedi.");
        }

        await WipeAsync(ct);
        _db.ChangeTracker.Clear();

        var admin = await CreateAdminAsync();
        await SeedContentAsync(admin.Id, ct);
        ClearFiles();
    }

    // ---------------- Silme ----------------

    /// <summary>Roller dışındaki bütün tablolar boşaltılır (kısıtlar geçici olarak kapatılır).</summary>
    private async Task WipeAsync(CancellationToken ct)
    {
        var tables = _db.Model.GetEntityTypes()
            .Where(t => t.GetTableName() is not null && t.GetViewName() is null && !t.IsOwned())
            .Select(t => $"[{t.GetSchema() ?? "dbo"}].[{t.GetTableName()}]")
            .Distinct()
            .Where(t => t is not ("[dbo].[AspNetRoles]" or "[dbo].[AspNetRoleClaims]"))
            .ToList();

        await using var transaction = await _db.Database.BeginTransactionAsync(ct);

        foreach (var table in tables)
        {
            await _db.Database.ExecuteSqlRawAsync($"ALTER TABLE {table} NOCHECK CONSTRAINT ALL", ct);
        }

        foreach (var table in tables)
        {
            await _db.Database.ExecuteSqlRawAsync($"DELETE FROM {table}", ct);
        }

        foreach (var table in tables)
        {
            await _db.Database.ExecuteSqlRawAsync($"ALTER TABLE {table} WITH CHECK CHECK CONSTRAINT ALL", ct);
        }

        await transaction.CommitAsync(ct);
    }

    /// <summary>Demo ziyaretçilerinin yüklediği görseller ve klasöre yazılan e-postalar.</summary>
    private void ClearFiles()
    {
        foreach (var folder in new[]
                 {
                     Path.Combine(_environment.ContentRootPath, "wwwroot", "uploads"),
                     Path.Combine(_environment.ContentRootPath, "App_Data", "private"),
                     _email.PickupDirectory
                 })
        {
            try
            {
                if (!string.IsNullOrWhiteSpace(folder) && Directory.Exists(folder))
                {
                    Directory.Delete(folder, recursive: true);
                }
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
                // kullanımda olan dosya kalsın; bir sonraki sıfırlamada silinir
            }
        }
    }

    // ---------------- Hesap ----------------

    private async Task<AppUser> CreateAdminAsync()
    {
        var admin = new AppUser
        {
            UserName = _options.AdminEmail,
            Email = _options.AdminEmail,
            EmailConfirmed = true,
            DisplayName = "Demo Yönetici",
            CreatedAt = DateTime.Now
        };

        var result = await _users.CreateAsync(admin, _options.AdminPassword);

        if (!result.Succeeded)
        {
            throw new InvalidOperationException("Demo hesabı oluşturulamadı: " + string.Join(" ", result.Errors.Select(e => e.Description)));
        }

        await _users.AddToRoleAsync(admin, AppRoles.Admin);
        return admin;
    }

    // ---------------- Örnek içerik ----------------

    private async Task SeedContentAsync(int adminId, CancellationToken ct)
    {
        var now = DateTime.Now;
        var shift = TimeSpan.FromDays(Math.Floor((DateTime.Today - SampleWeek).TotalDays / 7) * 7);

        // Etkinlikler (örnek veriden, tarihleri kaydırılarak)
        var events = SeedData.Events.Select(source =>
        {
            var e = Copy(source);
            e.StartDate += shift;
            e.EndDate += shift;
            e.CreatedAt = now;
            return e;
        }).ToList();
        _db.Events.AddRange(events);

        // Atölyeler ve oturumları
        foreach (var source in SeedData.Workshops)
        {
            var w = Copy(source);
            w.CreatedAt = now;
            w.Sessions = SeedData.WorkshopSessions
                .Where(s => s.WorkshopId == source.Id)
                .Select(s => new WorkshopSession { StartDate = s.StartDate + shift, EndDate = s.EndDate + shift })
                .ToList();
            _db.Workshops.Add(w);
        }

        // Örnek kurs: önümüzdeki dört cumartesi
        var saturday = DateTime.Today.AddDays(((int)DayOfWeek.Saturday - (int)DateTime.Today.DayOfWeek + 7) % 7 + 7);
        var course = new Workshop
        {
            Kind = WorkshopKind.Course,
            Title = "Marangozluğa İlk Adım: 4 Haftalık Başlangıç Kursu",
            DisplayTitle = "Marangozluğa İlk Adım:\n4 Haftalık Başlangıç Kursu",
            TitleEn = "First Steps in Carpentry: 4-Week Beginners' Course",
            Slug = "marangozluga-ilk-adim-ornek-kurs",
            Summary = "Yeni başlayanlara özel ahşap kursu: aletleri tanı, ilk eşyanı ve ilk oyuncağını yap.",
            SummaryEn = "A woodworking course for beginners: get to know the tools, make your first piece of furniture and your first toy.",
            Description = "Dört hafta boyunca, her cumartesi aynı küçük grupla çalışıyoruz.\n\nİlk derste marangoz aletleri ve makinelerinin güvenli kullanımını öğreniyor, ikinci derste ahşap türleriyle tanışıyoruz. Son iki derste ilk ahşap eşyanı ve ilk oyuncağını yapıp evine götürüyorsun.\n\nMalzemeler ücrete dahildir.",
            DescriptionEn = "We work with the same small group every Saturday for four weeks.\n\nIn the first lesson we learn to use the carpentry tools and machines safely; in the second we get to know different types of wood. In the last two lessons you make your first wooden piece and your first toy, and take them home.\n\nMaterials are included.",
            Location = "Kırmızı Fil Atölye\nKavaklıdere Mah. Bardacık Sok. No:14/B",
            LocationEn = "Kırmızı Fil Workshop\nKavaklıdere Mah. Bardacık Sok. No:14/B",
            Instructor = "Serdar G.",
            Level = CourseLevel.Beginner,
            AgeGroup = "Yetişkinler için",
            AgeGroupEn = "For adults",
            Prerequisites = "Gerekmez",
            PrerequisitesEn = "None",
            PricingNote = "Malzeme dahil",
            PricingNoteEn = "Materials included",
            Price = 3900,
            DepositAmount = 500,
            InstallmentCount = 3,
            Capacity = 6,
            IsPublished = true,
            CreatedAt = now,
            Sessions = new[] { "Aletler ve güvenli kullanım", "Ahşap türleriyle tanışma", "İlk ahşap eşyan", "İlk oyuncağın" }
                .Select((topic, i) => new WorkshopSession
                {
                    StartDate = saturday.AddDays(7 * i).AddHours(12),
                    EndDate = saturday.AddDays(7 * i).AddHours(15),
                    Topic = topic
                })
                .ToList()
        };
        _db.Workshops.Add(course);

        // Blog yazıları (yayın tarihi bugünü geçmez)
        var posts = SeedData.BlogPosts.Select(source =>
        {
            var p = Copy(source);
            p.CreatedAt = now;
            p.PublishedAt = source.PublishedAt + shift is DateTime at && at <= now ? at : now.AddDays(-source.Id);
            return p;
        }).ToList();
        _db.BlogPosts.AddRange(posts);

        await _db.SaveChangesAsync(ct);

        // Örnek kayıtlar (uydurma kişiler)
        _db.WorkshopRegistrations.AddRange(
            Registration(course.Id, "Ayşe Yılmaz", "ayse@example.com", paid: true),
            Registration(course.Id, "Mert Demir", "mert@example.com", paid: true),
            Registration(course.Id, "Zeynep Kaya", "zeynep@example.com", paid: false));

        if (events.FirstOrDefault(e => e.Participation == ParticipationType.Registration) is { } brunch)
        {
            _db.EventRegistrations.AddRange(
                new EventRegistration { EventId = brunch.Id, FullName = "Deniz Aydın", Email = "deniz@example.com", Status = RegistrationStatus.Confirmed, ConsentGivenAt = now, CreatedAt = now },
                new EventRegistration { EventId = brunch.Id, FullName = "Can Öztürk", Email = "can@example.com", Status = RegistrationStatus.Confirmed, ConsentGivenAt = now, CreatedAt = now });
        }

        SeedMenu(now);
        SeedSecondHand(adminId, now);
        SeedCash(adminId, now);

        var repairDay = events.Where(e => e.Category == EventCategories.Repair && e.StartDate > now).OrderBy(e => e.StartDate).FirstOrDefault();

        _db.RepairRequests.AddRange(
            new RepairRequest
            {
                FullName = "Elif Şahin", Email = "elif@example.com", ItemCategory = "Elektronik", ItemName = "Tost makinesi",
                ProblemDescription = "Fişe takınca ışığı yanıyor ama ısınmıyor.", EventId = repairDay?.Id, ConsentGivenAt = now, CreatedAt = now
            },
            new RepairRequest
            {
                FullName = "Burak Koç", Email = "burak@example.com", ItemCategory = "Mobilya", ItemName = "Ahşap sandalye",
                ProblemDescription = "Arka ayağı gevşedi, oturunca sallanıyor.", EventId = repairDay?.Id, ConsentGivenAt = now, CreatedAt = now.AddHours(-5)
            });

        _db.Suggestions.AddRange(
            new Suggestion { Name = "Selin", Topic = SuggestionTopic.Workshop, Message = "Cumartesi sabahları çocuklar için bir onarım atölyesi olsa çok güzel olur.", ConsentGivenAt = now, CreatedAt = now },
            new Suggestion { Topic = SuggestionTopic.Cafe, Message = "Menüye glutensiz bir tatlı eklenebilir mi?", ConsentGivenAt = now, CreatedAt = now.AddDays(-1) });

        _db.BlogSubmissions.Add(new BlogSubmission
        {
            Name = "Ece Arslan",
            Email = "ece@example.com",
            Title = "Annemin dikiş makinesini birlikte onardık",
            Text = "Yıllardır dolapta duran dikiş makinesini geçen ay tamir buluşmasına getirdik.\n\nMeğer tek sorun kopmuş bir kayışmış. Gönüllülerle birlikte yarım saatte değiştirdik; şimdi annemle birlikte perdeleri dikiyoruz.\n\nBir eşyayı onarmak, onunla ilgili hatıraları da geri getiriyor.",
            ConsentGivenAt = now,
            CreatedAt = now.AddHours(-3)
        });

        await _db.SaveChangesAsync(ct);
    }

    private static WorkshopRegistration Registration(int workshopId, string name, string email, bool paid)
    {
        var now = DateTime.Now;

        return new WorkshopRegistration
        {
            WorkshopId = workshopId,
            FullName = name,
            Email = email,
            Phone = "0555 000 00 00",
            Status = RegistrationStatus.Confirmed,
            ConsentGivenAt = now,
            CreatedAt = now,
            DepositAmount = 500,
            DepositTermsAcceptedAt = now,
            PaymentDueAt = paid ? null : now.AddDays(2),
            PaidAt = paid ? now : null
        };
    }

    private void SeedMenu(DateTime now)
    {
        var breakfast = new MenuCategory { Name = "Kahvaltı", NameEn = "Breakfast", Color = "yellow", SortOrder = 1, CreatedAt = now };
        var drinks = new MenuCategory { Name = "İçecekler", NameEn = "Drinks", Color = "blue", SortOrder = 2, CreatedAt = now };
        var sweets = new MenuCategory { Name = "Tatlılar", NameEn = "Desserts", Color = "red", SortOrder = 3, CreatedAt = now };

        breakfast.Items.AddRange(new[]
        {
            Item("Vegan serpme kahvaltı", "Vegan breakfast spread", "Humus, vegan peynirler, zeytin, reçeller, sebzeler ve köy ekmeği", 450, MenuTags.ContainsGluten | MenuTags.ContainsSesame, 1),
            Item("Tofu menemen", "Tofu menemen", "Domates, biber ve baharatlarla", 220, MenuTags.ContainsSoy | MenuTags.Spicy, 2),
            Item("Avokadolu ekmek", "Avocado toast", "Ekşi mayalı ekmek, avokado, çeri domates", 240, MenuTags.ContainsGluten, 3)
        });

        drinks.Items.AddRange(new[]
        {
            Item("Filtre kahve", "Filter coffee", null, 90, MenuTags.None, 1),
            Item("Yulaf sütlü latte", "Oat milk latte", null, 120, MenuTags.ContainsGluten, 2),
            Item("Ev yapımı limonata", "Homemade lemonade", "Taze nane ile", 100, MenuTags.NoAddedSugar, 3)
        });

        sweets.Items.AddRange(new[]
        {
            Item("Vegan brownie", "Vegan brownie", "Fındıklı", 150, MenuTags.ContainsGluten | MenuTags.ContainsNuts, 1),
            Item("Glutensiz havuçlu kek", "Gluten-free carrot cake", null, 160, MenuTags.GlutenFree | MenuTags.ContainsNuts, 2)
        });

        _db.MenuCategories.AddRange(breakfast, drinks, sweets);

        MenuItem Item(string name, string nameEn, string? description, decimal price, MenuTags tags, int order) => new()
        {
            Name = name,
            NameEn = nameEn,
            Description = description,
            Price = price,
            Tags = tags,
            SortOrder = order,
            CreatedAt = now
        };
    }

    private void SeedSecondHand(int adminId, DateTime now)
    {
        (string Title, string TitleEn, string Category, string? Size, string Condition, decimal? Price, SecondHandStatus Status)[] items =
        [
            ("Kot ceket", "Denim jacket", "Kıyafet", "M", "Az kullanılmış", 250, SecondHandStatus.Available),
            ("Seramik kupa seti (4 adet)", "Ceramic mug set (4)", "Mutfak", null, "Yeni gibi", 180, SecondHandStatus.Available),
            ("Kitap kolisi: romanlar", "Box of novels", "Kitap", null, "Kullanılmış", 150, SecondHandStatus.Reserved),
            ("Ahşap sehpa", "Wooden side table", "Mobilya", null, "Onarım gerekiyor", null, SecondHandStatus.Available),
            ("Masa lambası", "Desk lamp", "Elektronik", null, "Az kullanılmış", 200, SecondHandStatus.Sold)
        ];

        foreach (var x in items)
        {
            _db.SecondHandItems.Add(new SecondHandItem
            {
                Title = x.Title,
                TitleEn = x.TitleEn,
                Category = x.Category,
                Size = x.Size,
                Condition = x.Condition,
                Price = x.Price,
                Status = x.Status,
                ReservedAt = x.Status == SecondHandStatus.Reserved ? now : null,
                SoldAt = x.Status == SecondHandStatus.Sold ? now : null,
                CreatedByUserId = adminId,
                CreatedAt = now
            });
        }
    }

    /// <summary>Son üç hafta: günlük kafe geliri, bahşiş ve birkaç gider (her seferinde aynı sayılar).</summary>
    private void SeedCash(int adminId, DateTime now)
    {
        var random = new Random(2026);
        var monday = DateTime.Today.AddDays(-(((int)DateTime.Today.DayOfWeek + 6) % 7));

        for (var week = 2; week >= 0; week--)
        {
            var start = monday.AddDays(-7 * week);
            _db.CashPeriods.Add(new CashPeriod { StartDate = start, EndDate = start.AddDays(6), CarryOver = 1000, CreatedAt = now });

            for (var day = 0; day < 7; day++)
            {
                var date = start.AddDays(day);

                if (date > DateTime.Today)
                {
                    break;
                }

                if (date.DayOfWeek == DayOfWeek.Monday)
                {
                    continue; // kapalı
                }

                Add(date, CashEntryType.Income, Round(1800 + random.Next(0, 2200)), "Kafe satışları");
                Add(date, CashEntryType.Tip, Round(100 + random.Next(0, 350)), "Bahşiş");

                if (date.DayOfWeek == DayOfWeek.Tuesday)
                {
                    Add(date, CashEntryType.Expense, Round(1200 + random.Next(0, 900)), "Market alışverişi");
                }

                if (date.DayOfWeek == DayOfWeek.Thursday)
                {
                    Add(date, CashEntryType.Expense, Round(300 + random.Next(0, 300)), "Temizlik malzemesi");
                }

                if (date.DayOfWeek == DayOfWeek.Saturday)
                {
                    Add(date, CashEntryType.Income, Round(900 + random.Next(0, 600)), "Atölye ücreti");
                }
            }
        }

        static decimal Round(int value) => Math.Round(value / 10m) * 10;

        void Add(DateTime date, CashEntryType type, decimal amount, string description) =>
            _db.CashEntries.Add(new CashEntry
            {
                Date = date,
                Type = type,
                Amount = amount,
                Description = description,
                CreatedByUserId = adminId,
                CreatedAt = now
            });
    }

    /// <summary>Örnek kaydın kopyası (numara ve ilişkiler hariç).</summary>
    private static T Copy<T>(T source) where T : new()
    {
        var copy = new T();

        foreach (var property in typeof(T).GetProperties(BindingFlags.Public | BindingFlags.Instance))
        {
            if (!property.CanRead || !property.CanWrite || property.Name == "Id" || property.GetIndexParameters().Length > 0)
            {
                continue;
            }

            var type = Nullable.GetUnderlyingType(property.PropertyType) ?? property.PropertyType;

            if (type.IsPrimitive || type.IsEnum || type == typeof(string) || type == typeof(decimal) || type == typeof(DateTime))
            {
                property.SetValue(copy, property.GetValue(source));
            }
        }

        return copy;
    }
}
