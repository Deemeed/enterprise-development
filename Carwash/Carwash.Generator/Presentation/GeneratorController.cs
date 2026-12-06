using Carwash.Application.Contracts.Orders;
using Carwash.Generator.Domain;
using Carwash.Generator.Infrastructure;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging;

namespace Carwash.Generator.Presentation;

/// <summary>
/// Контроллер для ручного запуска генерации и отправки заказов через брокер
/// </summary>
/// <param name="producerService">Служба отправки сообщений</param>
/// <param name="logger">Логгер</param>
[Route("api/[controller]")]
[ApiController]
public class GeneratorController(IProducerService producerService, ILogger<GeneratorController> logger) : ControllerBase
{
    /// <summary>
    /// Генерирует заказы и отправляет их в брокер пачками
    /// </summary>
    /// <param name="batchSize">Размер пачки</param>
    /// <param name="payloadLimit">Общее количество заказов</param>
    /// <param name="waitTime">Пауза между пачками в секундах</param>
    /// <param name="cancellationToken">Токен отмены</param>
    /// <returns>Список отправленных контрактов</returns>
    [HttpGet]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status500InternalServerError)]
    public async Task<ActionResult<List<OrderCreateUpdateDto>>> Get(
        [FromQuery] int batchSize,
        [FromQuery] int payloadLimit,
        [FromQuery] int waitTime,
        CancellationToken cancellationToken)
    {
        if (batchSize <= 0 || payloadLimit <= 0 || waitTime < 0)
        {
            return BadRequest("batchSize и payloadLimit должны быть больше 0, waitTime не может быть отрицательным");
        }

        logger.LogInformation("Ручная генерация {limit} заказов пачками по {batch} с паузой {time} с",
            payloadLimit, batchSize, waitTime);
        try
        {
            var sent = new List<OrderCreateUpdateDto>(payloadLimit);
            while (sent.Count < payloadLimit)
            {
                var batch = OrderGenerator.Generate(Math.Min(batchSize, payloadLimit - sent.Count));
                await producerService.SendAsync(batch, cancellationToken);
                sent.AddRange(batch);
                await Task.Delay(TimeSpan.FromSeconds(waitTime), cancellationToken);
            }

            logger.LogInformation("{method} в {controller} выполнен успешно", nameof(Get), GetType().Name);
            return Ok(sent);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Ошибка в методе {method} контроллера {controller}", nameof(Get), GetType().Name);
            return StatusCode(StatusCodes.Status500InternalServerError, "Внутренняя ошибка сервера");
        }
    }
}
