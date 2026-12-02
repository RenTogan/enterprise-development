namespace CarWash.Infrastructure.PostgreSQL;

/// <summary>
/// Запись о полученном сообщении из очереди
/// </summary>
public class ReceivedOrder
{
    /// <summary>
    /// Id сообщения из брокера
    /// </summary>
    public Guid MessageId { get; set; }
}