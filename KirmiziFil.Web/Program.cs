using KirmiziFil.Business;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
// Form doğrulama mesajları seçili dile çevrilir (Türkçe mesaj anahtar, Resources/en.json)
builder.Services.AddSingleton<KirmiziFil.Web.Localization.Lang>();
builder.Services.AddSingleton<Microsoft.Extensions.Localization.IStringLocalizerFactory, KirmiziFil.Web.Localization.LangStringLocalizerFactory>();
builder.Services.AddControllersWithViews()
    .AddDataAnnotationsLocalization(options =>
        options.DataAnnotationLocalizerProvider = (type, factory) => factory.Create(type));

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

// Paneldeki "Türkçeden çevir" düğmesi: DeepL (anahtar User Secrets / ortam değişkeni DeepL__ApiKey)
builder.Services.Configure<KirmiziFil.Business.Translation.DeepLOptions>(builder.Configuration.GetSection("DeepL"));
builder.Services.AddHttpClient<KirmiziFil.Business.Translation.ITranslationService, KirmiziFil.Business.Translation.DeepLTranslationService>(client =>
    client.Timeout = TimeSpan.FromSeconds(30));

// Kasa → Google E-Tablolar (tek yönlü; ayarlar User Secrets / ortam değişkeni GoogleSheets__…)
builder.Services.Configure<KirmiziFil.Business.Cash.GoogleSheetsOptions>(builder.Configuration.GetSection("GoogleSheets"));
builder.Services.AddSingleton<KirmiziFil.Business.Cash.CashSheetStatus>();
builder.Services.AddSingleton<KirmiziFil.Business.Cash.CashSheetQueue>();
builder.Services.AddSingleton<KirmiziFil.Business.Cash.ICashSheetQueue>(sp => sp.GetRequiredService<KirmiziFil.Business.Cash.CashSheetQueue>());
builder.Services.AddScoped<KirmiziFil.Business.Cash.ICashSheetSync, KirmiziFil.Business.Cash.CashSheetSync>();
builder.Services.AddHostedService<KirmiziFil.Business.Cash.CashSheetWorker>();

// Demo site (Demo__Enabled=true): örnek içerik, gece sıfırlama; e-posta gönderilmez, Google tabloya ve DeepL'e bağlanılmaz
builder.Services.Configure<KirmiziFil.Business.Demo.DemoOptions>(builder.Configuration.GetSection("Demo"));
builder.Services.AddHostedService<KirmiziFil.Business.Demo.DemoResetWorker>();
var demo = builder.Configuration.GetSection("Demo").Get<KirmiziFil.Business.Demo.DemoOptions>() ?? new KirmiziFil.Business.Demo.DemoOptions();

if (demo.Enabled)
{
    builder.Services.PostConfigure<KirmiziFil.Business.Notifications.EmailOptions>(options => options.Mode = "Pickup");
    builder.Services.PostConfigure<KirmiziFil.Business.Cash.GoogleSheetsOptions>(options =>
    {
        options.SpreadsheetId = null;
        options.ServiceAccountKeyPath = null;
        options.ServiceAccountJson = null;
    });

    if (!demo.AllowTranslation)
    {
        builder.Services.PostConfigure<KirmiziFil.Business.Translation.DeepLOptions>(options => options.ApiKey = null);
    }
}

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

// Çeviri sözlüğü açılışta yüklensin (görünüm modelleri SiteCulture.T ile kullanır)
app.Services.GetRequiredService<KirmiziFil.Web.Localization.Lang>();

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

// Demo: demo hesabının şifresi ve kullanıcı yetkileri değiştirilemez (herkes aynı hesapla girer)
if (demo.Enabled)
{
    app.Use(async (context, next) =>
    {
        var path = context.Request.Path;
        var blocked = HttpMethods.IsPost(context.Request.Method)
            && (path.StartsWithSegments("/admin/sifre")
                || (path.StartsWithSegments("/admin/kullanicilar") && !path.StartsWithSegments("/admin/kullanicilar/ekle")));

        if (blocked)
        {
            context.Response.StatusCode = StatusCodes.Status403Forbidden;
            context.Response.ContentType = "text/html; charset=utf-8";
            await context.Response.WriteAsync(
                "<!DOCTYPE html><html lang=\"tr\"><meta charset=\"utf-8\"><body style=\"font-family:sans-serif;padding:2rem\">" +
                "<p>Demo sitede şifre ve kullanıcı yetkileri değiştirilemez (herkes aynı demo hesabıyla girer).</p>" +
                "<p><a href=\"javascript:history.back()\">← Geri dön</a></p></body></html>");
            return;
        }

        await next();
    });
}

app.MapStaticAssets();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}")
    .WithStaticAssets();


app.Run();
