using KirmiziFil.Business.Services;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace KirmiziFil.Business.Notifications;

/// <summary>
/// Saatte bir çalışır: asgari katılımcıya ulaşılmamış ve karar zamanı gelmiş atölye/etkinlikler
/// için yöneticilere bir kez e-posta gönderir. (Panelde uyarı zaten her an görünür.)
/// </summary>
public class DecisionReminderService : BackgroundService
{
    private static readonly TimeSpan Interval = TimeSpan.FromHours(1);

    private readonly IServiceScopeFactory _scopes;
    private readonly ILogger<DecisionReminderService> _logger;

    public DecisionReminderService(IServiceScopeFactory scopes, ILogger<DecisionReminderService> logger)
    {
        _scopes = scopes;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        // Uygulama açılırken veritabanı hazırlığıyla çakışmasın.
        await Task.Delay(TimeSpan.FromMinutes(1), stoppingToken);

        using var timer = new PeriodicTimer(Interval);

        do
        {
            try
            {
                using var scope = _scopes.CreateScope();
                var decisions = scope.ServiceProvider.GetRequiredService<IActivityDecisionService>();
                var count = await decisions.NotifyAdminsAsync();

                if (count > 0)
                {
                    _logger.LogInformation("{Count} karar hatırlatması yöneticilere gönderildi.", count);
                }

                // Eski bildirimleri temizle (90 günden eski)
                await scope.ServiceProvider.GetRequiredService<INotificationCenter>().CleanupAsync();
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                _logger.LogError(ex, "Karar hatırlatmaları kontrol edilirken hata oluştu.");
            }
        }
        while (await timer.WaitForNextTickAsync(stoppingToken));
    }
}
