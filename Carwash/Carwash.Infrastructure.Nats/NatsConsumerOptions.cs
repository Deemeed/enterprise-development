using System.ComponentModel.DataAnnotations;

namespace Carwash.Infrastructure.Nats;

/// <summary>
/// Параметры получения заказов из NATS
/// </summary>
public class NatsConsumerOptions
{
    /// <summary>
    /// Название секции в конфигурации
    /// </summary>
    public const string SectionName = "Nats";

    /// <summary>
    /// Название стрима JetStream
    /// </summary>
    [Required]
    public string StreamName { get; set; } = string.Empty;

    /// <summary>
    /// Сабджект, из которого читаются заказы
    /// </summary>
    [Required]
    public string SubjectName { get; set; } = string.Empty;

    /// <summary>
    /// Имя консьюмера
    /// </summary>
    [Required]
    public string ConsumerName { get; set; } = string.Empty;

    /// <summary>
    /// Максимальное число попыток подключения к брокеру
    /// </summary>
    [Range(1, 100)]
    public int ConnectRetryCount { get; set; } = 10;

    /// <summary>
    /// Задержка между попытками подключения
    /// </summary>
    [Range(1, 60)]
    public int ConnectRetryDelaySeconds { get; set; } = 2;
}
