using System;
using System.Collections.Generic;
using System.Linq;

namespace StoreAnalytics;

public sealed record Category(int Id, string Name);

public sealed record Supplier(int Id, string Name, decimal Rating);

public sealed record Product(
    int Id,
    string Name,
    int CategoryId,
    int? SupplierId,
    decimal Price,
    int StockQuantity,
    bool IsActive,
    DateTime CreatedAt);

public sealed record OrderItem(int ProductId, int Quantity, decimal UnitPrice);

public sealed record Order(
    int Id,
    int CustomerId,
    DateTime CreatedAt,
    IReadOnlyList<OrderItem> Items);

public sealed record ProductCatalogItem(
    int Id,
    string Name,
    string CategoryName,
    string SupplierName,
    decimal Price,
    decimal PriceWithTax,
    string StockStatus,
    bool IsActive);

public sealed record StoreAnalyticsReport(
    int TotalProducts,
    int ActiveProducts,
    int OutOfStockProducts,
    decimal TotalStockValue,
    decimal? AverageActiveProductPrice,
    IReadOnlyList<ProductCatalogItem> CatalogPage,
    IReadOnlyList<CategoryStockReport> Categories,
    IReadOnlyList<ProductSalesReport> TopSellingProducts);

public sealed record CategoryStockReport(
    string CategoryName,
    int ProductCount,
    int ActiveProductCount,
    int InStockProductCount,
    int TotalStockQuantity,
    decimal TotalStockValue,
    decimal? AveragePrice,
    decimal? MinPrice,
    decimal? MaxPrice);

public sealed record ProductSalesReport(
    int ProductId,
    string ProductName,
    int TotalQuantity,
    int OrdersCount,
    decimal Revenue);

public static class StoreAnalyticsService
{
    public static StoreAnalyticsReport BuildReport(
        IEnumerable<Category> categories,
        IEnumerable<Supplier> suppliers,
        IEnumerable<Product> products,
        IEnumerable<Order> orders,
        decimal? minPrice,
        decimal? maxPrice,
        int? categoryId,
        string? searchText,
        int pageNumber,
        int pageSize)
    {
        ArgumentNullException.ThrowIfNull(categories);
        ArgumentNullException.ThrowIfNull(suppliers);
        ArgumentNullException.ThrowIfNull(products);
        ArgumentNullException.ThrowIfNull(orders);

        if (pageNumber < 1)
        {
            throw new ArgumentOutOfRangeException(nameof(pageNumber));
        }

        if (pageSize < 1)
        {
            throw new ArgumentOutOfRangeException(nameof(pageSize));
        }

        if (minPrice.HasValue && maxPrice.HasValue &&
            minPrice.Value > maxPrice.Value)
        {
            throw new ArgumentException(
                "Минимальная цена не может быть больше максимальной.");
        }

        // Материализуем входные последовательности один раз:
        // они используются в нескольких независимых отчётах и проверках.
        List<Category> categoryList = categories.ToList();
        List<Supplier> supplierList = suppliers.ToList();
        List<Product> productList = products.ToList();
        List<Order> orderList = orders.ToList();

        Product? invalidProduct = productList.FirstOrDefault(product =>
            product.Price < 0 || product.StockQuantity < 0);

        if (invalidProduct is not null)
        {
            throw new ArgumentException(
                $"Некорректные данные товара с ID {invalidProduct.Id}: " +
                "цена и остаток не могут быть отрицательными.");
        }

        OrderItem? invalidOrderItem = orderList
            .SelectMany(order => order.Items)
            .FirstOrDefault(item =>
                item.Quantity <= 0 || item.UnitPrice < 0);

        if (invalidOrderItem is not null)
        {
            throw new ArgumentException(
                "В заказе найдена позиция с неположительным количеством " +
                "или отрицательной ценой.");
        }

        // Общие показатели рассчитываются по всем товарам,
        // а не только по отфильтрованному каталогу.
        int totalProducts = productList.Count;
        int activeProducts = productList.Count(product => product.IsActive);
        int outOfStockProducts = productList.Count(
            product => product.StockQuantity == 0);

        decimal totalStockValue = productList.Sum(
            product => product.Price * product.StockQuantity);

        decimal? averageActiveProductPrice = productList
            .Where(product => product.IsActive)
            .Select(product => (decimal?)product.Price)
            .Average();

        // Any проверяет, существует ли хотя бы один товар без остатка.
        bool hasOutOfStockProducts = productList.Any(
            product => product.StockQuantity == 0);

        // All проверяет, что цены всех товаров неотрицательны.
        // При пустой коллекции All вернёт true.
        bool allPricesAreNonNegative = productList.All(
            product => product.Price >= 0);

        // FirstOrDefault вернёт первый дорогой товар или null,
        // если такого товара нет.
        Product? firstExpensiveProduct = productList.FirstOrDefault(
            product => product.Price > 100_000m);

        // Single подходит, потому что ID категории должен быть уникальным.
        // В демонстрации ниже используется существующий уникальный ID.
        Category? selectedCategory = categoryList.Count > 0
            ? categoryList.Single(category => category.Id == categoryList[0].Id)
            : null;

        // Динамическая фильтрация каталога.
        IEnumerable<Product> filteredProducts = productList;

        filteredProducts = filteredProducts.Where(
            product => product.IsActive);

        if (minPrice.HasValue)
        {
            filteredProducts = filteredProducts.Where(
                product => product.Price >= minPrice.Value);
        }

        if (maxPrice.HasValue)
        {
            filteredProducts = filteredProducts.Where(
                product => product.Price <= maxPrice.Value);
        }

        if (categoryId.HasValue)
        {
            filteredProducts = filteredProducts.Where(
                product => product.CategoryId == categoryId.Value);
        }

        if (!string.IsNullOrWhiteSpace(searchText))
        {
            filteredProducts = filteredProducts.Where(product =>
                product.Name.Contains(
                    searchText,
                    StringComparison.OrdinalIgnoreCase));
        }

        filteredProducts = filteredProducts.Where(
            product => product.StockQuantity > 0);

        // Левое соединение с категориями и поставщиками:
        // товар сохранится даже при отсутствии связанной записи.
        IEnumerable<ProductCatalogItem> catalogQuery =
            from product in filteredProducts
            join category in categoryList
                on product.CategoryId equals category.Id into categoryGroup
            from category in categoryGroup.DefaultIfEmpty()
            join supplier in supplierList
                on product.SupplierId equals (int?)supplier.Id
                into supplierGroup
            from supplier in supplierGroup.DefaultIfEmpty()
            select new ProductCatalogItem(
                product.Id,
                product.Name,
                category?.Name ?? "Неизвестная категория",
                supplier?.Name ?? "Не указан",
                product.Price,
                decimal.Round(
                    product.Price * 1.2m,
                    2,
                    MidpointRounding.AwayFromZero),
                product.StockQuantity == 0
                    ? "Нет в наличии"
                    : product.StockQuantity <= 5
                        ? "Мало осталось"
                        : "В наличии",
                product.IsActive);

        // Перед Skip/Take нужна сортировка: без неё порядок элементов
        // не гарантирован, поэтому страницы могут быть непредсказуемыми.
        // Id — дополнительный уникальный критерий при совпадении цены
        // и названия, он делает порядок детерминированным.
        // Ранний ToList() загрузил бы все товары до фильтрации и пагинации.
        int skipCount = (pageNumber - 1) * pageSize;

        List<ProductCatalogItem> catalogPage = catalogQuery
            .OrderBy(item => item.Price)
            .ThenBy(item => item.Name)
            .ThenBy(item => item.Id)
            .Skip(skipCount)
            .Take(pageSize)
            .ToList();

        // Отчёт строится по всем категориям, поэтому пустые категории
        // также будут присутствовать в результате.
        List<CategoryStockReport> categoryReports = categoryList
            .GroupJoin(
                productList,
                category => category.Id,
                product => product.CategoryId,
                (category, categoryProducts) =>
                {
                    List<Product> categoryProductList =
                        categoryProducts.ToList();

                    return new CategoryStockReport(
                        category.Name,
                        categoryProductList.Count,
                        categoryProductList.Count(product => product.IsActive),
                        categoryProductList.Count(
                            product => product.StockQuantity > 0),
                        categoryProductList.Sum(
                            product => product.StockQuantity),
                        categoryProductList.Sum(
                            product => product.Price * product.StockQuantity),
                        categoryProductList
                            .Select(product => (decimal?)product.Price)
                            .Average(),
                        categoryProductList
                            .Select(product => (decimal?)product.Price)
                            .Min(),
                        categoryProductList
                            .Select(product => (decimal?)product.Price)
                            .Max());
                })
            .OrderBy(report => report.CategoryName)
            .ToList();

        // Группировка по составному ключу: категория и диапазон цены
        // шириной 500. Выводится отдельно и не входит в DTO отчёта.
        var priceGroups = productList
            .GroupBy(product => new
            {
                product.CategoryId,
                LowerBound = decimal.Floor(product.Price / 500m) * 500m
            })
            .OrderBy(group => group.Key.CategoryId)
            .ThenBy(group => group.Key.LowerBound)
            .Select(group => new
            {
                group.Key.CategoryId,
                group.Key.LowerBound,
                ProductCount = group.Count()
            })
            .ToList();

        // SelectMany разворачивает Items каждого заказа в одну плоскую
        // последовательность. Select сохранил бы вложенные коллекции.
        var orderLines = orderList.SelectMany(
            order => order.Items,
            (order, item) => new
            {
                OrderId = order.Id,
                OrderDate = order.CreatedAt,
                ProductId = item.ProductId,
                item.Quantity,
                item.UnitPrice,
                LineTotal = item.Quantity * item.UnitPrice
            });

        // Join — внутреннее соединение: товар без продаж в рейтинг не попадёт.
        // Distinct нужен, чтобы повторные строки одного товара в одном заказе
        // считались как один заказ, а не как несколько.
        List<ProductSalesReport> topSellingProducts = orderLines
            .Join(
                productList,
                orderLine => orderLine.ProductId,
                product => product.Id,
                (orderLine, product) => new
                {
                    product.Id,
                    product.Name,
                    orderLine.OrderId,
                    orderLine.Quantity,
                    orderLine.LineTotal
                })
            .GroupBy(item => new { item.Id, item.Name })
            .Select(group => new ProductSalesReport(
                group.Key.Id,
                group.Key.Name,
                group.Sum(item => item.Quantity),
                group.Select(item => item.OrderId).Distinct().Count(),
                group.Sum(item => item.LineTotal)))
            .OrderByDescending(report => report.Revenue)
            .ThenByDescending(report => report.TotalQuantity)
            .ThenBy(report => report.ProductName)
            .ThenBy(report => report.ProductId)
            .Take(5)
            .ToList();

        // Демонстрация AsQueryable: список остаётся в памяти.
        // Это не создаёт SQL и не переносит выполнение в БД.
        IQueryable<Product> queryableProducts = productList.AsQueryable();
        int queryableCount = queryableProducts
            .Where(product => product.IsActive)
            .Count();

        // AsEnumerable задаёт границу LINQ to Objects.
        // После него дальнейшие операторы выполняются в приложении.
        IEnumerable<Product> enumerableProducts = queryableProducts
            .AsEnumerable()
            .Where(product => product.Name.Length > 0);

        // Отложенное выполнение: запрос ещё не вычислен до перечисления.
        IEnumerable<Product> deferredQuery = productList.Where(
            product => product.Price > 100m);

        // ToList создаёт снимок результата на текущий момент.
        List<Product> materializedSnapshot = deferredQuery.ToList();

        // Переменные используются для демонстрации требуемых операторов.
        // Их значения можно посмотреть при отладке.
        _ = hasOutOfStockProducts;
        _ = allPricesAreNonNegative;
        _ = firstExpensiveProduct;
        _ = selectedCategory;
        _ = priceGroups;
        _ = queryableCount;
        _ = enumerableProducts;
        _ = materializedSnapshot;

        return new StoreAnalyticsReport(
            totalProducts,
            activeProducts,
            outOfStockProducts,
            totalStockValue,
            averageActiveProductPrice,
            catalogPage,
            categoryReports,
            topSellingProducts);
    }
}

public static class TestDataFactory
{
    public static List<Category> CreateCategories() =>
    [
        new(1, "Электроника"),
        new(2, "Бытовая техника"),
        new(3, "Аксессуары"),
        new(4, "Мебель"),
        new(5, "Книги") // Категория без товаров.
    ];

    public static List<Supplier> CreateSuppliers() =>
    [
        new(1, "ТехноПоставка", 4.8m),
        new(2, "ДомМаркет", 4.6m),
        new(3, "АксессуарПлюс", 4.5m),
        new(4, "МебельСнаб", 4.7m),
        new(5, "Новый поставщик", 4.2m) // Нет товаров.
    ];

    public static List<Product> CreateProducts() =>
    [
        new(1, "Ноутбук", 1, 1, 75000m, 8, true, new(2026, 1, 15)),
        new(2, "Смартфон", 1, 1, 45000m, 12, true, new(2026, 1, 16)),
        new(3, "Монитор", 1, 1, 25000m, 6, true, new(2026, 1, 17)),
        new(4, "Клавиатура", 3, 3, 2500m, 20, true, new(2026, 1, 18)),
        new(5, "Мышь", 3, 3, 2500m, 0, true, new(2026, 1, 19)),
        new(6, "Наушники", 3, null, 5000m, 4, true, new(2026, 1, 20)),
        new(7, "Телевизор", 1, 1, 65000m, 3, true, new(2026, 1, 21)),
        new(8, "Пылесос", 2, 2, 18000m, 7, true, new(2026, 1, 22)),
        new(9, "Холодильник", 2, 2, 55000m, 2, true, new(2026, 1, 23)),
        new(10, "Микроволновка", 2, 2, 9000m, 10, true, new(2026, 1, 24)),
        new(11, "Стол", 4, 4, 12000m, 5, true, new(2026, 1, 25)),
        new(12, "Стул", 4, 4, 4000m, 15, true, new(2026, 1, 26)),
        new(13, "Лампа", 4, 4, 2500m, 9, true, new(2026, 1, 27)),
        new(14, "Флеш-накопитель", 3, 3, 800m, 30, true, new(2026, 1, 28)),
        new(15, "Планшет", 1, 1, 30000m, 0, false, new(2026, 1, 29)),
        new(16, "Принтер", 1, 1, 16000m, 4, true, new(2026, 1, 30)),
        new(17, "Чайник", 2, 2, 3500m, 11, true, new(2026, 2, 1)),
        new(18, "Кофемашина", 2, 2, 22000m, 2, true, new(2026, 2, 2)),
        new(19, "Веб-камера", 1, 1, 2500m, 13, true, new(2026, 2, 3)),
        new(20, "Графический планшет", 1, 1, 14000m, 6, true, new(2026, 2, 4))
    ];

    public static List<Order> CreateOrders() =>
    [
        new(1, 101, new(2026, 2, 10),
        [
            new(1, 1, 75000m),
            new(4, 2, 2500m),
            new(6, 1, 5000m)
        ]),
        new(2, 102, new(2026, 2, 11),
        [
            new(2, 1, 45000m),
            new(4, 1, 2500m),
            new(8, 1, 18000m)
        ]),
        new(3, 103, new(2026, 2, 12),
        [
            new(1, 1, 75000m),
            new(10, 2, 9000m),
            new(12, 4, 4000m)
        ]),
        new(4, 104, new(2026, 2, 13),
        [
            new(3, 1, 25000m),
            new(7, 1, 65000m),
            new(14, 3, 800m)
        ]),
        new(5, 105, new(2026, 2, 14),
        [
            new(2, 1, 45000m),
            new(9, 1, 55000m),
            new(11, 1, 12000m)
        ]),
        new(6, 106, new(2026, 2, 15),
        [
            new(1, 1, 75000m),
            new(17, 2, 3500m),
            new(18, 1, 22000m)
        ]),
        new(7, 107, new(2026, 2, 16),
        [
            new(4, 2, 2500m),
            new(6, 1, 5000m),
            new(13, 2, 2500m)
        ]),
        new(8, 108, new(2026, 2, 17),
        [
            new(3, 1, 25000m),
            new(8, 1, 18000m),
            new(20, 1, 14000m)
        ])
    ];
}

public static class Program
{
    public static void Main()
    {
        List<Category> categories = TestDataFactory.CreateCategories();
        List<Supplier> suppliers = TestDataFactory.CreateSuppliers();
        List<Product> products = TestDataFactory.CreateProducts();
        List<Order> orders = TestDataFactory.CreateOrders();

        StoreAnalyticsReport report = StoreAnalyticsService.BuildReport(
            categories,
            suppliers,
            products,
            orders,
            minPrice: null,
            maxPrice: null,
            categoryId: null,
            searchText: null,
            pageNumber: 1,
            pageSize: 10);

        Console.WriteLine("=== Общие показатели ===");
        Console.WriteLine($"Всего товаров: {report.TotalProducts}");
        Console.WriteLine($"Активных товаров: {report.ActiveProducts}");
        Console.WriteLine($"Нет в наличии: {report.OutOfStockProducts}");
        Console.WriteLine($"Стоимость всех запасов: {report.TotalStockValue:N2}");
        Console.WriteLine(
            $"Средняя цена активного товара: " +
            $"{report.AverageActiveProductPrice:N2}");

        Console.WriteLine("\n=== Каталог (страница 1) ===");
        foreach (ProductCatalogItem item in report.CatalogPage)
        {
            Console.WriteLine(
                $"{item.Id}. {item.Name} | {item.CategoryName} | " +
                $"{item.SupplierName} | {item.Price:N2} | " +
                $"с НДС: {item.PriceWithTax:N2} | {item.StockStatus}");
        }

        Console.WriteLine("\n=== Остатки по категориям ===");
        foreach (CategoryStockReport item in report.Categories)
        {
            Console.WriteLine(
                $"{item.CategoryName}: товаров {item.ProductCount}, " +
                $"остаток {item.TotalStockQuantity}, " +
                $"стоимость {item.TotalStockValue:N2}, " +
                $"средняя цена {item.AveragePrice?.ToString("N2") ?? "нет данных"}");
        }

        Console.WriteLine("\n=== Топ-5 продаж ===");
        foreach (ProductSalesReport item in report.TopSellingProducts)
        {
            Console.WriteLine(
                $"{item.ProductName}: продано {item.TotalQuantity}, " +
                $"заказов {item.OrdersCount}, выручка {item.Revenue:N2}");
        }
    }
}
