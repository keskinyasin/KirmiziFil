using KirmiziFil.DataAccess.Repositories;
using KirmiziFil.Dto;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace KirmiziFil.Business.Services;

/// <summary>Süresinde ödenmeyen rezervasyonları iptal eder (yer bekleme listesindeki sıradakine geçer).</summary>
public interface IPaymentExpiryService
{
    /// <summary>İptal edilen kayıt sayısı.</summary>
    Task<int> RunAsync(DateTime now);
}

public class PaymentExpiryService : IPaymentExpiryService
{
    private readonly IPaymentRepository _payments;
    private readonly IRegistrationAdminService _registrations;
    private readonly ILogger<PaymentExpiryService> _logger;

    public PaymentExpiryService(IPaymentRepository payments, IRegistrationAdminService registrations, ILogger<PaymentExpiryService> logger)
    {
        _payments = payments;
        _registrations = registrations;
        _logger = logger;
    }

    public async Task<int> RunAsync(DateTime now)
    {
        var cancelled = 0;

        foreach (var expired in await _payments.GetExpiredAsync(now))
        {
            try
            {
                var target = expired.IsEvent ? RegistrationTarget.Event : RegistrationTarget.Workshop;
                var result = await _registrations.CancelForNonPaymentAsync(target, expired.ActivityId, expired.RegistrationId);
                cancelled += result.Succeeded ? 1 : 0;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Ödenmeyen rezervasyon iptal edilemedi: {Expired}", expired);
            }
        }

        return cancelled;
    }
}

/// <summary>Ödenmeyen rezervasyonları 10 dakikada bir kontrol eder.</summary>
public class PaymentExpiryWorker : BackgroundService
{
    private static readonly TimeSpan Interval = TimeSpan.FromMinutes(10);

    private readonly IServiceScopeFactory _scopes;
    private readonly ILogger<PaymentExpiryWorker> _logger;

    public PaymentExpiryWorker(IServiceScopeFactory scopes, ILogger<PaymentExpiryWorker> logger)
    {
        _scopes = scopes;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        // Uygulama açılırken veritabanı hazırlığıyla çakışmasın.
        await Task.Delay(TimeSpan.FromSeconds(120), stoppingToken);

        using var timer = new PeriodicTimer(Interval);

        do
        {
            try
            {
                using var scope = _scopes.CreateScope();
                var count = await scope.ServiceProvider.GetRequiredService<IPaymentExpiryService>().RunAsync(DateTime.Now);

                if (count > 0)
                {
                    _logger.LogInformation("{Count} ödenmeyen rezervasyon iptal edildi.", count);
                }
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                _logger.LogError(ex, "Ödenmeyen rezervasyonlar kontrol edilirken hata oluştu.");
            }
        }
        while (await timer.WaitForNextTickAsync(stoppingToken));
    }
}
