using System.ComponentModel.DataAnnotations;

namespace Carwash.Generator.Nats.Options;

/// <summary>
/// Параметры отправки заказов в NATS
/// </summary>
public class NatsProducerOptions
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
    /// Сабджект, в который публикуются заказы
    /// </summary>
    [Required]
    public string SubjectName { get; set; } = string.Empty;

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
