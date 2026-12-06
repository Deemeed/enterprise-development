using Carwash.Generator.Domain;
using Carwash.Generator.Infrastructure;
using Carwash.Generator.Options;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace Carwash.Generator.Application;

/// <summary>
/// Фоновая служба, которая при старте генерирует PayloadLimit заказов и отправляет их пачками по BatchSize с паузой WaitTime секунд
/// </summary>
/// <param name="options">Параметры генерации</param>
/// <param name="scopeFactory">Фабрика скоупов DI</param>
/// <param name="logger">Логгер</param>
public class OrderGeneratorService(
    IOptions<GeneratorOptions> options,
    IServiceScopeFactory scopeFactory,
    ILogger<OrderGeneratorService> logger) : BackgroundService
{
    /// <inheritdoc/>
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        var settings = options.Value;
        logger.LogInformation("Начинаем отправку {total} заказов пачками по {batch} с интервалом {time} с",
            settings.PayloadLimit, settings.BatchSize, settings.WaitTime);

        using var scope = scopeFactory.CreateScope();
        var producer = scope.ServiceProvider.GetRequiredService<IProducerService>();

        var counter = 0;
        while (counter < settings.PayloadLimit && !stoppingToken.IsCancellationRequested)
        {
            var batch = OrderGenerator.Generate(Math.Min(settings.BatchSize, settings.PayloadLimit - counter));
            await producer.SendAsync(batch, stoppingToken);
            counter += batch.Count;
            await Task.Delay(TimeSpan.FromSeconds(settings.WaitTime), stoppingToken);
        }

        logger.LogInformation("Отправка завершена: отправлено {total} заказов", counter);
    }
}
