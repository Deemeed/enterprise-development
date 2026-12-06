using System.Text.Json;
using Carwash.Application.Contracts.Orders;
using Carwash.Generator.Infrastructure;
using Carwash.Generator.Nats.Options;
using Microsoft.Extensions.Options;
using NATS.Client.Core;
using NATS.Client.JetStream;
using NATS.Client.JetStream.Models;
using NATS.Net;

namespace Carwash.Generator.Nats.Infrastructure;

/// <summary>
/// Отправка контрактов заказов в стрим NATS
/// </summary>
/// <param name="connection">Подключение к NATS</param>
/// <param name="options">Параметры NATS</param>
/// <param name="logger">Логгер</param>
public class CarwashNatsProducer(
    INatsConnection connection,
    IOptions<NatsProducerOptions> options,
    ILogger<CarwashNatsProducer> logger) : IProducerService
{
    private readonly NatsProducerOptions _options = options.Value;
    private readonly SemaphoreSlim _initLock = new(1, 1);
    private INatsJSContext? _context;

    /// <inheritdoc/>
    public async Task SendAsync(IList<OrderCreateUpdateDto> batch, CancellationToken cancellationToken)
    {
        var context = await GetContextAsync(cancellationToken);

        var payload = JsonSerializer.SerializeToUtf8Bytes(batch);
        var ack = await context.PublishAsync(_options.SubjectName, payload, cancellationToken: cancellationToken);
        ack.EnsureSuccess();

        logger.LogInformation("Отправлена пачка из {count} заказов в {subject} (стрим {stream}, seq {seq})",
            batch.Count, _options.SubjectName, _options.StreamName, ack.Seq);
    }

    /// <summary>
    /// Подключается к NATS, при неудачной попытка делает ретрай, задержка между попытками увеличивается с каждой итерацией
    /// </summary>
    private async Task<INatsJSContext> GetContextAsync(CancellationToken cancellationToken)
    {
        if (_context is not null)
        {
            return _context;
        }

        await _initLock.WaitAsync(cancellationToken);
        try
        {
            if (_context is not null)
            {
                return _context;
            }

            for (var attempt = 1; ; attempt++)
            {
                try
                {
                    await connection.ConnectAsync();
                    var context = connection.CreateJetStreamContext();
                    await context.CreateOrUpdateStreamAsync(
                        new StreamConfig(_options.StreamName, [_options.SubjectName]), cancellationToken);

                    logger.LogInformation("Подключение к NATS установлено, стрим {stream} готов", _options.StreamName);
                    _context = context;
                    return context;
                }
                catch (Exception ex) when (attempt < _options.ConnectRetryCount && !cancellationToken.IsCancellationRequested)
                {
                    var delay = TimeSpan.FromSeconds(Math.Min(_options.ConnectRetryDelaySeconds * Math.Pow(2, attempt - 1), 30));
                    logger.LogWarning(ex, "Попытка {attempt}/{max} подключения к NATS не удалась, повтор через {delay} с",
                        attempt, _options.ConnectRetryCount, delay.TotalSeconds);
                    await Task.Delay(delay, cancellationToken);
                }
            }
        }
        finally
        {
            _initLock.Release();
        }
    }
}
