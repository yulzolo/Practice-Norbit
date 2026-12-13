namespace OrdersDemo;

/// <summary>
/// Расчитывает итоговую стоимость одной позиции заказа.
/// </summary>
/// <param name="item">Исходная позиция заказа.</param>
/// <param name="transformedUnitPrice">Цена за единицу после преобразования.</param>
/// <returns>Итоговая стоимость позиции.</returns>
public delegate decimal ItemTotalCalculator(
    OrderItem item,
    decimal transformedUnitPrice);

/// <summary>
/// Товарная позиция заказа.
/// </summary>
public sealed class OrderItem
{
    public OrderItem(string name, decimal price, int quantity)
    {
        Name = name;
        Price = price;
        Quantity = quantity;
    }

    public string Name { get; }
    public decimal Price { get; }
    public int Quantity { get; }
}

/// <summary>
/// Данные события завершения обработки заказа.
/// </summary>
public sealed class OrderProcessedEventArgs : EventArgs
{
    public OrderProcessedEventArgs(
        int orderId,
        decimal total,
        int processedItemsCount,
        DateTimeOffset processedAt)
    {
        OrderId = orderId;
        Total = total;
        ProcessedItemsCount = processedItemsCount;
        ProcessedAt = processedAt;
    }

    public int OrderId { get; }
    public decimal Total { get; }
    public int ProcessedItemsCount { get; }
    public DateTimeOffset ProcessedAt { get; }
}
