using Bogus;
using Carwash.Application.Contracts.Orders;

namespace Carwash.Generator.Domain;

/// <summary>
/// Генератор контрактов заказов на основе Bogus
/// </summary>
public static class OrderGenerator
{
    /// <summary>
    /// Максимальный идентификатор клиента
    /// </summary>
    private const int MaxClientId = 11;

    /// <summary>
    /// Максимальный идентификатор автомобиля
    /// </summary>
    private const int MaxCarId = 11;

    /// <summary>
    /// Максимальный идентификатор услуги
    /// </summary>
    private const int MaxServiceId = 11;

    /// <summary>
    /// Количество боксов автомойки
    /// </summary>
    private const int BoxCount = 5;

    private static readonly Faker<OrderCreateUpdateDto> _faker = new Faker<OrderCreateUpdateDto>("ru")
        .CustomInstantiator(f => new OrderCreateUpdateDto(
            ClientId: f.Random.Int(1, MaxClientId),
            CarId: f.Random.Int(1, MaxCarId),
            ServiceId: f.Random.Int(1, MaxServiceId),
            BoxNumber: f.Random.Int(1, BoxCount),
            StartTime: DateTime.Today
                .AddDays(f.Random.Int(0, 30))
                .AddHours(f.Random.Int(8, 20))
                .AddMinutes(f.Random.Int(0, 3) * 15)));

    /// <summary>
    /// Генерирует заданное количество контрактов заказов
    /// </summary>
    /// <param name="count">Количество заказов</param>
    /// <returns>Список сгенерированных контрактов</returns>
    public static List<OrderCreateUpdateDto> Generate(int count) => _faker.Generate(count);
}
