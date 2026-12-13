using System.Text;
using OrdersDemo;

Console.OutputEncoding = Encoding.UTF8;

var items = new[]
{
    new OrderItem("Ноутбук", 1200m, 1),
    new OrderItem("Мышь", 25m, 2),
    new OrderItem("Клавиатура", 80m, 1),
    new OrderItem("Кабель", 5m, 3)
};

// Переменные, которые захватываются лямбдами (замыкания).
var minPrice = 10m;
var taxRate = 0.2m;

Predicate<OrderItem> shouldProcess = item => item.Price >= minPrice;

// Скидка и округление не захватывают переменные, поэтому static.
// Налог использует taxRate, поэтому это замыкание.
Func<decimal, decimal> transformPrice = Compose(
    static price => price * 0.9m,
    price => price * (1 + taxRate),
    static price => decimal.Round(price, 2));

ItemTotalCalculator calculate = static (item, price) => price * item.Quantity;

// Мультикаст-делегат: журнал пишется в консоль и в список.
var journal = new List<string>();
Action<string> consoleLog = message => Console.WriteLine($"  [LOG] {message}");
Action<string> journalLog = journal.Add;

var log = consoleLog;
log += journalLog;

// События: подписчики и счетчик, захватывающий переменную.
var processor = new OrderProcessor();
var processedOrders = 0;

EventHandler<OrderProcessedEventArgs> counter =
    (sender, e) => processedOrders++;

EventHandler<OrderProcessedEventArgs> faultySubscriber =
    (sender, e) => throw new InvalidOperationException(
        "Подписчик не смог отправить уведомление.");

processor.OrderProcessed += PrintOrderProcessed;
processor.OrderProcessed += faultySubscriber;
processor.OrderProcessed += counter;

Console.WriteLine("=== Заказ 1: три подписчика, один из них падает ===");

var firstTotal = processor.Process(
    1,
    items,
    shouldProcess,
    transformPrice,
    calculate,
    log);

Console.WriteLine($"Итого: {firstTotal:F2}");
Console.WriteLine($"Заказов обработано счетчиком: {processedOrders}");

Console.WriteLine();
Console.WriteLine("=== Заказ 2: отписка и другие делегаты ===");

// Отписаться можно только по той же ссылке на делегат.
processor.OrderProcessed -= faultySubscriber;
log -= journalLog;

var secondTotal = processor.Process(
    2,
    items,
    static item => item.Quantity > 0,
    transformPrice,
    CalculateWithBulkDiscount,
    log);

Console.WriteLine($"Итого: {secondTotal:F2}");
Console.WriteLine($"Заказов обработано счетчиком: {processedOrders}");
Console.WriteLine($"Записей в журнале (после отписки не растет): {journal.Count}");

Console.WriteLine();
Console.WriteLine("=== Проверка аргументов ===");

RunSafely(
    "orderId = 0",
    () => processor.Process(0, items, shouldProcess, transformPrice, calculate));

RunSafely(
    "shouldProcess = null",
    () => processor.Process(3, items, null!, transformPrice, calculate));

RunSafely(
    "отрицательная цена",
    () => processor.Process(
        4,
        new[] { new OrderItem("Брак", -1m, 1) },
        shouldProcess,
        transformPrice,
        calculate));

/// <summary>
/// Собирает несколько преобразований цены в одно, по порядку.
/// </summary>
static Func<decimal, decimal> Compose(params Func<decimal, decimal>[] steps)
{
    return price =>
    {
        var current = price;

        foreach (var step in steps)
        {
            current = step(current);
        }

        return current;
    };
}

/// <summary>
/// Расчет с оптовой скидкой 5% от трех штук. Подходит под ItemTotalCalculator.
/// </summary>
static decimal CalculateWithBulkDiscount(OrderItem item, decimal price)
{
    var total = price * item.Quantity;

    return item.Quantity >= 3 ? decimal.Round(total * 0.95m, 2) : total;
}

/// <summary>
/// Подписчик события: печатает данные обработанного заказа.
/// </summary>
static void PrintOrderProcessed(object? sender, OrderProcessedEventArgs e)
{
    Console.WriteLine(
        $"  [EVENT] Заказ №{e.OrderId}: {e.Total:F2}, " +
        $"позиций: {e.ProcessedItemsCount}, {e.ProcessedAt:HH:mm:ss}");
}

/// <summary>
/// Выполняет действие и показывает ошибку проверки аргументов.
/// </summary>
static void RunSafely(string title, Action action)
{
    try
    {
        action();
        Console.WriteLine($"{title}: ошибки нет.");
    }
    catch (ArgumentException ex)
    {
        Console.WriteLine($"{title}: {ex.GetType().Name}");
        Console.WriteLine($"  {ex.Message}");
    }
}
