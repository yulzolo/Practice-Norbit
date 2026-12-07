using System.Text;
using ProductsDemo;

Console.OutputEncoding = Encoding.UTF8;
Console.InputEncoding = Encoding.UTF8;

Console.WriteLine("=== Ввод данных о товаре ===");

var name = ReadString("Наименование: ");
var manufacturer = ReadString("Производитель: ");
var price = ReadDecimal("Цена: ", 0, decimal.MaxValue);
var productionDate = ReadDate("Дата производства (дд.мм.гггг): ");
var shelfLifeDays = ReadInt("Срок годности (в днях): ", 1, 36500);

Product product;

if (ReadYesNo("Товар со скидкой? (д/н): "))
{
    var discount = ReadDecimal("Размер скидки (%): ", 0, 100);

    // Полиморфизм: переменная базового типа хранит объект-наследник.
    product = new DiscountedProduct(
        name,
        manufacturer,
        price,
        productionDate,
        shelfLifeDays,
        discount);
}
else
{
    product = new Product(
        name,
        manufacturer,
        price,
        productionDate,
        shelfLifeDays);
}

Console.WriteLine();
Console.WriteLine("=== Результат ===");

// Вызовется ToString того типа, который реально создан.
Console.WriteLine(product);

Console.WriteLine(product.IsExpired(DateTime.Today)
    ? "Статус: срок годности истек."
    : "Статус: товар годен.");

/// <summary>
/// Запрашивает непустую строку.
/// </summary>
static string ReadString(string prompt)
{
    while (true)
    {
        Console.Write(prompt);
        var input = Console.ReadLine();

        if (!string.IsNullOrWhiteSpace(input))
        {
            return input.Trim();
        }

        Console.WriteLine("Значение не может быть пустым.");
    }
}

/// <summary>
/// Запрашивает число decimal в заданном диапазоне.
/// </summary>
static decimal ReadDecimal(string prompt, decimal min, decimal max)
{
    while (true)
    {
        Console.Write(prompt);

        if (decimal.TryParse(Console.ReadLine(), out var value)
            && value >= min
            && value <= max)
        {
            return value;
        }

        Console.WriteLine($"Введите число от {min} до {max}.");
    }
}

/// <summary>
/// Запрашивает целое число в заданном диапазоне.
/// </summary>
static int ReadInt(string prompt, int min, int max)
{
    while (true)
    {
        Console.Write(prompt);

        if (int.TryParse(Console.ReadLine(), out var value)
            && value >= min
            && value <= max)
        {
            return value;
        }

        Console.WriteLine($"Введите целое число от {min} до {max}.");
    }
}

/// <summary>
/// Запрашивает дату.
/// </summary>
static DateTime ReadDate(string prompt)
{
    while (true)
    {
        Console.Write(prompt);

        if (DateTime.TryParse(Console.ReadLine(), out var value))
        {
            return value;
        }

        Console.WriteLine("Некорректная дата. Пример: 25.12.2026.");
    }
}

/// <summary>
/// Запрашивает ответ да/нет.
/// </summary>
static bool ReadYesNo(string prompt)
{
    while (true)
    {
        Console.Write(prompt);
        var input = Console.ReadLine()?.Trim().ToLowerInvariant();

        if (input is "д" or "да" or "y" or "yes")
        {
            return true;
        }

        if (input is "н" or "нет" or "n" or "no")
        {
            return false;
        }

        Console.WriteLine("Введите «д» или «н».");
    }
}
