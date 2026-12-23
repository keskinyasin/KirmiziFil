using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace KirmiziFil.Business.Demo;

/// <summary>Demo sitede verileri her gece (DemoOptions.ResetHour) örnek içeriğe döndürür.</summary>
public sealed class DemoResetWorker : BackgroundService
{
    private readonly DemoOptions _options;
    private readonly IServiceScopeFactory _scopes;
    private readonly ILogger<DemoResetWorker> _logger;

    public DemoResetWorker(IOptions<DemoOptions> options, IServiceScopeFactory scopes, ILogger<DemoResetWorker> logger)
    {
        _options = options.Value;
        _scopes = scopes;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        if (!_options.Enabled)
        {
            return;
        }

        try
        {
            while (!stoppingToken.IsCancellationRequested)
            {
                var now = DateTime.Now;
                var next = now.Date.AddHours(Math.Clamp(_options.ResetHour, 0, 23));

                if (next <= now)
                {
                    next = next.AddDays(1);
                }

                await Task.Delay(next - now, stoppingToken);

                try
                {
                    using var scope = _scopes.CreateScope();
                    await scope.ServiceProvider.GetRequiredService<DemoSeeder>().ResetAsync(stoppingToken);
                    _logger.LogInformation("Demo veriler sıfırlandı.");
                }
                catch (Exception ex) when (ex is not OperationCanceledException)
                {
                    _logger.LogError(ex, "Demo veriler sıfırlanamadı.");
                }
            }
        }
        catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
        {
            // uygulama kapanıyor
        }
    }
}
