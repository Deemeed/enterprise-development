using System.Text.Json;
using Carwash.Application.Contracts.Orders;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using NATS.Client.Core;
using NATS.Client.JetStream;
using NATS.Client.JetStream.Models;
using NATS.Net;

namespace Carwash.Infrastructure.Nats;

/// <summary>
/// Фоновая служба, читающая пачки заказов из стрима NATS JetStream
/// и передающая их в службу заказов для сохранения в БД.
/// Подключение к брокеру выполняется с повторными попытками (экспоненциальная задержка);
/// если брокер так и не стал доступен, служба падает с ошибкой
/// </summary>
/// <param name="connection">Подключение к NATS</param>
/// <param name="options">Параметры NATS</param>
/// <param name="scopeFactory">Фабрика скоупов DI</param>
/// <param name="logger">Логгер</param>
public class CarwashNatsConsumer(
    INatsConnection connection,
    IOptions<NatsConsumerOptions> options,
    IServiceScopeFactory scopeFactory,
    ILogger<CarwashNatsConsumer> logger) : BackgroundService
{
    private readonly NatsConsumerOptions _options = options.Value;

    /// <inheritdoc/>
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        var consumer = await CreateConsumerWithRetryAsync(stoppingToken);
        logger.LogInformation("Начато чтение заказов из {subject} (стрим {stream})", _options.SubjectName, _options.StreamName);

        try
        {
            await foreach (var message in consumer.ConsumeAsync<byte[]>(cancellationToken: stoppingToken))
            {
                await HandleMessageAsync(message, stoppingToken);
            }
        }
        catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
        {
            logger.LogInformation("Чтение из NATS остановлено из-за завершения приложения");
        }
    }

    /// <summary>
    /// Обрабатывает одно сообщение: дессериализует пачку, сохраняет и подтверждает
    /// </summary>
    private async Task HandleMessageAsync(INatsJSMsg<byte[]> message, CancellationToken stoppingToken)
    {
        IList<OrderCreateUpdateDto>? batch;
        try
        {
            batch = JsonSerializer.Deserialize<IList<OrderCreateUpdateDto>>(message.Data);
        }
        catch (JsonException ex)
        {
            logger.LogError(ex, "Не удалось разобрать сообщение из {subject}, оно будет отброшено", message.Subject);
            await message.AckTerminateAsync(cancellationToken: stoppingToken);
            return;
        }

        if (batch is null || batch.Count == 0)
        {
            await message.AckAsync(cancellationToken: stoppingToken);
            return;
        }

        try
        {
            using var scope = scopeFactory.CreateScope();
            var orderService = scope.ServiceProvider.GetRequiredService<IOrderService>();
            var saved = await orderService.ReceiveOrders(batch, stoppingToken);

            await message.AckAsync(cancellationToken: stoppingToken);
            logger.LogInformation("Получена пачка из {count} заказов, сохранено {saved}", batch.Count, saved);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            logger.LogError(ex, "Ошибка при сохранении пачки из {subject}, сообщение будет доставлено повторно", message.Subject);
            await message.NakAsync(delay: TimeSpan.FromSeconds(5), cancellationToken: stoppingToken);
        }
    }

    /// <summary>
    /// Подключается к NATS, создаёт стрим и консьюмер с повторными попытками
    /// </summary>
    private async Task<INatsJSConsumer> CreateConsumerWithRetryAsync(CancellationToken stoppingToken)
    {
        for (var attempt = 1; ; attempt++)
        {
            try
            {
                await connection.ConnectAsync();
                var context = connection.CreateJetStreamContext();

                await context.CreateOrUpdateStreamAsync(
                    new StreamConfig(_options.StreamName, [_options.SubjectName]), stoppingToken);

                return await context.CreateOrUpdateConsumerAsync(_options.StreamName, new ConsumerConfig(_options.ConsumerName)
                {
                    FilterSubject = _options.SubjectName,
                    AckPolicy = ConsumerConfigAckPolicy.Explicit,
                    DeliverPolicy = ConsumerConfigDeliverPolicy.All,
                    AckWait = TimeSpan.FromSeconds(30),
                    MaxDeliver = 5
                }, stoppingToken);
            }
            catch (Exception ex) when (attempt < _options.ConnectRetryCount && !stoppingToken.IsCancellationRequested)
            {
                var delay = TimeSpan.FromSeconds(Math.Min(_options.ConnectRetryDelaySeconds * Math.Pow(2, attempt - 1), 30));
                logger.LogWarning(ex, "Попытка {attempt}/{max} подключения к NATS не удалась, повтор через {delay} с",
                    attempt, _options.ConnectRetryCount, delay.TotalSeconds);
                await Task.Delay(delay, stoppingToken);
            }
        }
    }
}
