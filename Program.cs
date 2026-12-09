
using System;
using System.Collections.Generic;

namespace OnlineStore;

// Информация о товарной позиции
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

// Информация о завершенном заказе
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

// Пользовательский делегат для расчета стоимости позиции
public delegate decimal ItemTotalCalculator(
    OrderItem item,
    decimal transformedUnitPrice);

// Класс обработки заказов
public sealed class OrderProcessor
{
    public event EventHandler<OrderProcessedEventArgs>? OrderProcessed;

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
                nameof(orderId), "ID заказа должен быть положительным.");
        }

        decimal orderTotal = 0;
        int processedItemsCount = 0;

        log?.Invoke($"Начало обработки заказа №{orderId}");

        foreach (OrderItem item in items)
        {
            if (item is null)
            {
                throw new ArgumentException(
                    "Заказ содержит пустую товарную позицию.",
                    nameof(items));
            }

            if (item.Price < 0)
            {
                throw new ArgumentException(
                    $"Цена товара {item.Name} не может быть отрицательной.");
            }

            if (item.Quantity <= 0)
            {
                throw new ArgumentException(
                    $"Количество товара {item.Name} должно быть положительным.");
            }

            // Проверяем, нужно ли обрабатывать товар
            if (!shouldProcess(item))
            {
                log?.Invoke($"Товар {item.Name} исключен из расчета.");
                continue;
            }

            // Преобразуем цену товара
            decimal transformedPrice = transformPrice(item.Price);

            if (transformedPrice < 0)
            {
                throw new InvalidOperationException(
                    "Преобразованная цена не может быть отрицательной.");
            }

            log?.Invoke(
                $"Цена товара {item.Name}: {item.Price} -> {transformedPrice}");

            // Рассчитываем стоимость позиции
            decimal itemTotal = calculateItemTotal(item, transformedPrice);

            if (itemTotal < 0)
            {
                throw new InvalidOperationException(
                    "Стоимость позиции не может быть отрицательной.");
            }

            orderTotal += itemTotal;
            processedItemsCount++;

            log?.Invoke(
                $"Стоимость позиции {item.Name}: {itemTotal}");
        }

        log?.Invoke(
            $"Обработка заказа №{orderId} завершена. Итог: {orderTotal}");

        // Формируем информацию о завершенном заказе
        var eventArgs = new OrderProcessedEventArgs(
            orderId,
            orderTotal,
            processedItemsCount,
            DateTimeOffset.UtcNow);

        // Вызываем событие
        OnOrderProcessed(eventArgs, log);

        return orderTotal;
    }

    // Уведомляем всех подписчиков независимо друг от друга
    private void OnOrderProcessed(
        OrderProcessedEventArgs e,
        Action<string>? log)
    {
        EventHandler<OrderProcessedEventArgs>? handlers = OrderProcessed;

        if (handlers is null)
        {
            return;
        }

        foreach (Delegate subscriber in handlers.GetInvocationList())
        {
            var handler =
                (EventHandler<OrderProcessedEventArgs>)subscriber;

            try
            {
                handler(this, e);
            }
            catch (Exception exception)
            {
                log?.Invoke(
                    $"Ошибка обработчика события: {exception.Message}");
            }
        }
    }
}

// Главная программа
public class Program
{
    public static void Main()
    {
        var processor = new OrderProcessor();

        // Создаем список товаров
        var items = new List<OrderItem>
        {
            new("Ноутбук", 120000m, 1),
            new("Мышь", 2500m, 2),
            new("Подарок — наклейки", 0m, 1)
        };

        // Журналирование через Action
        var logEntries = new List<string>();

        Action<string> logger = message =>
            Console.WriteLine($"[ЖУРНАЛ] {message}");

        // Добавляем второй обработчик к делегату
        logger += message => logEntries.Add(message);

        // Predicate: исключаем подарочные товары
        Predicate<OrderItem> shouldProcess =
            static item => !item.Name.StartsWith(
                "Подарок", StringComparison.OrdinalIgnoreCase);

        // Замыкание: скидка хранится во внешней переменной
        decimal discountRate = 0.10m;

        Func<decimal, decimal> transformPrice = price =>
            Math.Round(
                price * (1m - discountRate),
                2,
                MidpointRounding.AwayFromZero);

        // Пользовательский делегат со static-лямбдой
        ItemTotalCalculator calculateItemTotal =
            static (item, transformedUnitPrice) =>
                transformedUnitPrice * item.Quantity;

        // Первый подписчик
        EventHandler<OrderProcessedEventArgs> customerHandler =
            (_, args) =>
            {
                Console.WriteLine(
                    $"[ПОКУПАТЕЛЬ] Заказ №{args.OrderId} обработан. " +
                    $"Сумма: {args.Total}");
            };

        // Второй подписчик с намеренно созданной ошибкой
        EventHandler<OrderProcessedEventArgs> faultyHandler =
            (_, _) =>
            {
                throw new InvalidOperationException(
                    "Сервис уведомлений временно недоступен.");
            };

        // Третий подписчик
        EventHandler<OrderProcessedEventArgs> statisticsHandler =
            (_, args) =>
            {
                Console.WriteLine(
                    $"[СТАТИСТИКА] Обработано позиций: " +
                    $"{args.ProcessedItemsCount}");
            };

        // Подписываем обработчики на событие
        processor.OrderProcessed += faultyHandler;
        processor.OrderProcessed += customerHandler;
        processor.OrderProcessed += statisticsHandler;

        Console.WriteLine("=== ПЕРВЫЙ ЗАКАЗ ===");

        decimal firstTotal = processor.Process(
            1001,
            items,
            shouldProcess,
            transformPrice,
            calculateItemTotal,
            logger);

        Console.WriteLine($"Итог первого заказа: {firstTotal}");

        // Отписываемся от события
        processor.OrderProcessed -= statisticsHandler;

        // Изменяем скидку: замыкание увидит новое значение
        discountRate = 0.15m;

        Console.WriteLine();
        Console.WriteLine("=== ВТОРОЙ ЗАКАЗ ===");

        decimal secondTotal = processor.Process(
            1002,
            items,
            shouldProcess,
            transformPrice,
            calculateItemTotal,
            logger);

        Console.WriteLine($"Итог второго заказа: {secondTotal}");

        Console.WriteLine();
        Console.WriteLine(
            $"Количество записей в журнале: {logEntries.Count}");
    }
}
