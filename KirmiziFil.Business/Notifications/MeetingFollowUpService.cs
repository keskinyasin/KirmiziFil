using KirmiziFil.Business.Services;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace KirmiziFil.Business.Notifications;

/// <summary>
/// Saatte bir bakar (gündüz 09–20 arası): durumu belli olmayan toplantı kararları için yöneticilere,
/// Toplantılar izni olan editörlere ve sorumlu kişiye hatırlatır. Her karar için haftada en fazla bir kez.
/// </summary>
public class MeetingFollowUpService : BackgroundService
{
    private static readonly TimeSpan Interval = TimeSpan.FromHours(1);

    private readonly IServiceScopeFactory _scopes;
    private readonly ILogger<MeetingFollowUpService> _logger;

    public MeetingFollowUpService(IServiceScopeFactory scopes, ILogger<MeetingFollowUpService> logger)
    {
        _scopes = scopes;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        await Task.Delay(TimeSpan.FromMinutes(2), stoppingToken);

        using var timer = new PeriodicTimer(Interval);

        do
        {
            if (DateTime.Now.Hour is < 9 or >= 20)
            {
                continue;
            }

            try
            {
                using var scope = _scopes.CreateScope();
                var count = await scope.ServiceProvider.GetRequiredService<IMeetingService>().SendFollowUpsAsync();

                if (count > 0)
                {
                    _logger.LogInformation("{Count} toplantı kararı için hatırlatma gönderildi.", count);
                }
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                _logger.LogError(ex, "Toplantı kararı hatırlatmaları gönderilirken hata oluştu.");
            }
        }
        while (await timer.WaitForNextTickAsync(stoppingToken));
    }
}
