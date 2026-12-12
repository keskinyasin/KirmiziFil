using KirmiziFil.Business;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
builder.Services.AddControllersWithViews();

builder.Services.AddRouting(options => options.LowercaseUrls = true);

// Business + DataAccess katmanları (DbContext, repository'ler, servisler)
var connectionString = builder.Configuration.GetConnectionString("DefaultConnection")
    ?? throw new InvalidOperationException("'DefaultConnection' bağlantı dizesi bulunamadı.");

builder.Services.AddBusinessLayer(connectionString);

// E-posta: geliştirmede gönderilmez, App_Data/emails klasörüne .eml dosyası olarak yazılır.
builder.Services.Configure<KirmiziFil.Business.Notifications.EmailOptions>(builder.Configuration.GetSection("Email"));
builder.Services.PostConfigure<KirmiziFil.Business.Notifications.EmailOptions>(options =>
{
    if (string.IsNullOrWhiteSpace(options.PickupDirectory))
    {
        options.PickupDirectory = Path.Combine(builder.Environment.ContentRootPath, "App_Data", "emails");
    }
});

// Telefon/bilgisayar bildirimleri: anahtarlar ayarlarda yoksa ilk çalıştırmada App_Data/push-keys.json'a üretilir.
builder.Services.Configure<KirmiziFil.Business.Notifications.PushOptions>(builder.Configuration.GetSection("Push"));
builder.Services.PostConfigure<KirmiziFil.Business.Notifications.PushOptions>(options =>
{
    if (string.IsNullOrWhiteSpace(options.KeyFile))
    {
        options.KeyFile = Path.Combine(builder.Environment.ContentRootPath, "App_Data", "push-keys.json");
    }
});

// Sitedeki sabit yazıların İngilizcesi (Resources/en.json); dil TR/EN düğmesiyle seçilir
builder.Services.AddSingleton<KirmiziFil.Web.Localization.Lang>();

// Panelden yüklenen görseller (wwwroot/uploads)
builder.Services.AddSingleton<KirmiziFil.Web.Services.ImageStorage>();

// Admin paneli giriş çerezi
builder.Services.ConfigureApplicationCookie(options =>
{
    options.Cookie.Name = "KirmiziFil.Admin";
    options.Cookie.HttpOnly = true;
    options.Cookie.SameSite = SameSiteMode.Lax;
    options.LoginPath = "/admin/giris";
    options.LogoutPath = "/admin/cikis";
    options.AccessDeniedPath = "/admin/yetkisiz";
    options.ExpireTimeSpan = TimeSpan.FromHours(8);
    options.SlidingExpiration = true;
});

var app = builder.Build();

// Roller ve (User Secrets'ta tanımlıysa) ilk yönetici
await app.Services.InitializeBusinessLayerAsync(app.Configuration);

// Configure the HTTP request pipeline.
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    // The default HSTS value is 30 days. You may want to change this for production scenarios, see https://aka.ms/aspnetcore-hsts.
    app.UseHsts();
}

app.UseHttpsRedirection();

// Derleme sırasında bilinen dosyalar MapStaticAssets ile, sonradan yüklenen görseller (uploads) bununla sunulur.
app.UseStaticFiles();

// Dil: tarih/sayı biçimi hep Türkçe (₺, virgül); yazılar Türkçe ya da İngilizce.
// Sıra: panel hep Türkçe → ?lang=en → çerez (TR/EN düğmesi) → Türkçe.
var supportedUiCultures = new[] { new System.Globalization.CultureInfo("tr-TR"), new System.Globalization.CultureInfo("en") };
app.UseRequestLocalization(new Microsoft.AspNetCore.Builder.RequestLocalizationOptions
{
    DefaultRequestCulture = new Microsoft.AspNetCore.Localization.RequestCulture("tr-TR", "tr-TR"),
    SupportedCultures = new[] { new System.Globalization.CultureInfo("tr-TR") },
    SupportedUICultures = supportedUiCultures,
    RequestCultureProviders = new List<Microsoft.AspNetCore.Localization.IRequestCultureProvider>
    {
        new KirmiziFil.Web.Localization.AdminTurkishCultureProvider(),
        new Microsoft.AspNetCore.Localization.QueryStringRequestCultureProvider { QueryStringKey = "lang", UIQueryStringKey = "lang" },
        new Microsoft.AspNetCore.Localization.CookieRequestCultureProvider()
    }
});

app.UseRouting();

app.UseAuthentication();
app.UseAuthorization();

app.MapStaticAssets();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}")
    .WithStaticAssets();


app.Run();
