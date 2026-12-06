using Carwash.Application.Contracts.Orders;

namespace Carwash.Generator.Infrastructure;

/// <summary>
/// Интерфейс службы, отправляющей контракты через брокер сообщений
/// </summary>
public interface IProducerService
{
    /// <summary>
    /// Отправляет пачку контрактов заказов
    /// </summary>
    /// <param name="batch">Пачка контрактов</param>
    /// <param name="cancellationToken">Токен отмены</param>
    public Task SendAsync(IList<OrderCreateUpdateDto> batch, CancellationToken cancellationToken);
}
