namespace OrdersDemo;

/// <summary>
/// Обрабатывает заказы с помощью переданных делегатов.
/// </summary>
public sealed class OrderProcessor
{
    /// <summary>
    /// Возникает после успешной обработки заказа.
    /// </summary>
    public event EventHandler<OrderProcessedEventArgs>? OrderProcessed;

    /// <summary>
    /// Обрабатывает заказ и возвращает его итоговую стоимость.
    /// </summary>
    /// <param name="orderId">Номер заказа, больше нуля.</param>
    /// <param name="items">Позиции заказа.</param>
    /// <param name="shouldProcess">Разрешает или исключает позицию.</param>
    /// <param name="transformPrice">Преобразует цену за единицу.</param>
    /// <param name="calculateItemTotal">Считает стоимость позиции.</param>
    /// <param name="log">Необязательный обработчик журнала.</param>
    /// <returns>Итоговая стоимость заказа.</returns>
    public decimal Process(
        int orderId,
        IEnumerable<OrderItem> items,
        Predicate<OrderItem> shouldProcess,
        Func<decimal, decimal> transformPrice,
        ItemTotalCalculator calculateItemTotal,
        Action<string>? log = null)
    {
        ArgumentNullException.ThrowIfNull(items);
        ArgumentNullException.ThrowIfNull(shouldProcess);
        ArgumentNullException.ThrowIfNull(transformPrice);
        ArgumentNullException.ThrowIfNull(calculateItemTotal);

        if (orderId <= 0)
        {
            throw new ArgumentOutOfRangeException(
                nameof(orderId),
                orderId,
                "Номер заказа должен быть положительным.");
        }

        log?.Invoke($"Начало обработки заказа №{orderId}.");

        var total = 0m;
        var processedCount = 0;

        foreach (var item in items)
        {
            ValidateItem(item);

            if (!shouldProcess(item))
            {
                log?.Invoke($"Товар «{item.Name}» исключен из расчета.");
                continue;
            }

            var transformedPrice = transformPrice(item.Price);
            log?.Invoke(
                $"Цена «{item.Name}»: {item.Price:F2} -> {transformedPrice:F2}.");

            var itemTotal = calculateItemTotal(item, transformedPrice);
            log?.Invoke(
                $"Стоимость «{item.Name}» ({item.Quantity} шт.): {itemTotal:F2}.");

            total += itemTotal;
            processedCount++;
        }

        log?.Invoke($"Заказ №{orderId} обработан. Итого: {total:F2}.");

        var args = new OrderProcessedEventArgs(
            orderId,
            total,
            processedCount,
            DateTimeOffset.Now);

        try
        {
            OnOrderProcessed(args);
        }
        catch (AggregateException ex)
        {
            // Заказ уже обработан, поэтому ошибки подписчиков
            // только попадают в журнал и не ломают результат.
            foreach (var inner in ex.InnerExceptions)
            {
                log?.Invoke($"Ошибка подписчика: {inner.Message}");
            }
        }

        return total;
    }

    /// <summary>
    /// Вызывает каждого подписчика отдельно, чтобы сбой одного
    /// не мешал остальным. Собранные ошибки выбрасываются вместе.
    /// </summary>
    private void OnOrderProcessed(OrderProcessedEventArgs e)
    {
        var handlers = OrderProcessed;

        if (handlers is null)
        {
            return;
        }

        List<Exception>? errors = null;

        foreach (EventHandler<OrderProcessedEventArgs> handler
            in handlers.GetInvocationList())
        {
            try
            {
                handler(this, e);
            }
            catch (Exception ex) when (ex is not OutOfMemoryException)
            {
                errors ??= new List<Exception>();
                errors.Add(ex);
            }
        }

        if (errors is not null)
        {
            throw new AggregateException(errors);
        }
    }

    /// <summary>
    /// Проверяет корректность позиции заказа.
    /// </summary>
    private static void ValidateItem(OrderItem? item)
    {
        if (item is null)
        {
            throw new ArgumentException(
                "Заказ содержит пустую позицию.",
                "items");
        }

        if (item.Price < 0)
        {
            throw new ArgumentOutOfRangeException(
                "items",
                item.Price,
                $"Цена товара «{item.Name}» не может быть отрицательной.");
        }

        if (item.Quantity <= 0)
        {
            throw new ArgumentOutOfRangeException(
                "items",
                item.Quantity,
                $"Количество товара «{item.Name}» должно быть положительным.");
        }
    }
}
