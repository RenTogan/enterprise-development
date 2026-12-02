namespace CarWash.Contracts.Messaging;

/// <summary>
/// Запрос доступных Id из базы для генерации заказа
/// </summary>
public sealed record GetOrderReferences;

/// <summary>
/// Списки существующих Id клиентов, машин и услуг
/// </summary>
public sealed record OrderReferences(int[] ClientIds, int[] CarIds, int[] ServiceIds);

/// <summary>
/// Настройки очереди для заказов
/// </summary>
public static class OrderQueue
{
    /// <summary>
    /// Имя очереди, которую слушает сервер
    /// </summary>
    public const string Name = "generated-orders";
}