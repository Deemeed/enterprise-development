namespace Carwash.Application.Contracts.Orders;

/// <summary>
/// Интерфейс службы приложения для заказов
/// </summary>
public interface IOrderService : IApplicationService<OrderDto, OrderCreateUpdateDto, int>
{
    /// <summary>
    /// Принимает пачку сгенерированных заказов валидации и сохранения БД
    /// </summary>
    /// <param name="orders">Список Dto заказов</param>
    /// <param name="cancellationToken">Токен отмены</param>
    /// <returns>Количество сохранённых заказов</returns>
    public Task<int> ReceiveOrders(IList<OrderCreateUpdateDto> orders, CancellationToken cancellationToken);
}
