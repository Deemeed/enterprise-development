using Carwash.Domain;
using Carwash.Domain.Entities;
using Carwash.Application.Contracts;
using Carwash.Application.Contracts.Orders;
using Microsoft.Extensions.Logging;

namespace Carwash.Application.Services;

/// <summary>
/// Служба для CRUD-операций над заказами
/// </summary>
/// <param name="orderRepository">Репозиторий заказов</param>
/// <param name="clientRepository">Репозиторий клиентов</param>
/// <param name="carRepository">Репозиторий автомобилей</param>
/// <param name="serviceRepository">Репозиторий услуг</param>
/// <param name="logger">Логгер</param>
public class OrderService(IRepository<Order, int> orderRepository,
    IRepository<Client, int> clientRepository, IRepository<Car, int> carRepository,
    IRepository<Service, int> serviceRepository, ILogger<OrderService> logger) :
    IOrderService
{
    /// <inheritdoc/>
    public async Task<OrderDto> Create(OrderCreateUpdateDto dto)
    {
        var client = await clientRepository.Read(dto.ClientId) ?? throw new KeyNotFoundException($"Клиент с Id={dto.ClientId} не существует");
        var car = await carRepository.Read(dto.CarId) ?? throw new KeyNotFoundException($"Автомобиль с Id={dto.CarId} не существует");
        var service = await serviceRepository.Read(dto.ServiceId) ?? throw new KeyNotFoundException($"Услуга с Id={dto.ServiceId} не существует");

        var order = Mapper.Map(dto, client, car, service);

        var result = await orderRepository.Create(order);

        return Mapper.Map(result);
    }
    
    /// <inheritdoc/>
    public async Task<bool> Delete(int id) => await orderRepository.Delete(id);

    /// <inheritdoc/>
    public async Task<OrderDto?> Read(int id)
    {
        var order = await orderRepository.Read(id);

        if (order == null)
            return null;

        return Mapper.Map(order);
    }
    
    /// <inheritdoc/>
    public async Task<IList<OrderDto>> ReadAll() => Mapper.Map(await orderRepository.ReadAll());
    
    /// <inheritdoc/>
    public async Task<OrderDto> Update(OrderCreateUpdateDto dto, int id)
    {
        var client = await clientRepository.Read(dto.ClientId) ?? throw new KeyNotFoundException($"Клиент с Id={dto.ClientId} не существует");
        var car = await carRepository.Read(dto.CarId) ?? throw new KeyNotFoundException($"Автомобиль с Id={dto.CarId} не существует");
        var service = await serviceRepository.Read(dto.ServiceId) ?? throw new KeyNotFoundException($"Услуга с Id={dto.ServiceId} не существует");

        var order = Mapper.Map(dto, client, car, service);
        order.Id = id;

        var result = await orderRepository.Update(order);

        return Mapper.Map(result);
    }

    /// <inheritdoc/>
    public async Task<int> ReceiveOrders(IList<OrderCreateUpdateDto> orders, CancellationToken cancellationToken)
    {
        var clients = (await clientRepository.ReadAll()).ToDictionary(c => c.Id);
        var cars = (await carRepository.ReadAll()).ToDictionary(c => c.Id);
        var services = (await serviceRepository.ReadAll()).ToDictionary(s => s.Id);

        var saved = 0;
        foreach (var dto in orders)
        {
            cancellationToken.ThrowIfCancellationRequested();

            if (!clients.TryGetValue(dto.ClientId, out var client))
            {
                logger.LogWarning("Заказ пропущен: клиент с Id={clientId} не существует {@order}", dto.ClientId, dto);
                continue;
            }
            if (!cars.TryGetValue(dto.CarId, out var car))
            {
                logger.LogWarning("Заказ пропущен: автомобиль с Id={carId} не существует {@order}", dto.CarId, dto);
                continue;
            }
            if (!services.TryGetValue(dto.ServiceId, out var service))
            {
                logger.LogWarning("Заказ пропущен: услуга с Id={serviceId} не существует {@order}", dto.ServiceId, dto);
                continue;
            }
            if (dto.BoxNumber <= 0)
            {
                logger.LogWarning("Заказ пропущен: некорректный номер бокса {box} {@order}", dto.BoxNumber, dto);
                continue;
            }

            await orderRepository.Create(Mapper.Map(dto, client, car, service));
            saved++;
        }

        logger.LogInformation("Из пачки {total} заказов сохранено {saved}, пропущено {skipped}",
            orders.Count, saved, orders.Count - saved);
        return saved;
    }
}
