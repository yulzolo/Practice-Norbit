namespace ProductsDemo;

/// <summary>
/// Товар: наименование, производитель, цена, дата производства, срок годности.
/// </summary>
public class Product
{
    // Инкапсуляция: поля закрыты, доступ только через свойства с валидацией.
    private string _name = string.Empty;
    private string _manufacturer = string.Empty;
    private decimal _price;
    private int _shelfLifeDays;

    /// <summary>
    /// Создает товар. Некорректные значения приводят к исключению.
    /// </summary>
    /// <param name="name">Наименование.</param>
    /// <param name="manufacturer">Производитель.</param>
    /// <param name="price">Цена (не может быть отрицательной).</param>
    /// <param name="productionDate">Дата производства.</param>
    /// <param name="shelfLifeDays">Срок годности в днях (больше нуля).</param>
    public Product(
        string name,
        string manufacturer,
        decimal price,
        DateTime productionDate,
        int shelfLifeDays)
    {
        Name = name;
        Manufacturer = manufacturer;
        Price = price;
        ProductionDate = productionDate;
        ShelfLifeDays = shelfLifeDays;
    }

    /// <summary>
    /// Наименование товара.
    /// </summary>
    public string Name
    {
        get => _name;
        set
        {
            if (string.IsNullOrWhiteSpace(value))
            {
                throw new ArgumentException(
                    "Наименование не может быть пустым.",
                    nameof(value));
            }

            _name = value.Trim();
        }
    }

    /// <summary>
    /// Производитель товара.
    /// </summary>
    public string Manufacturer
    {
        get => _manufacturer;
        set
        {
            if (string.IsNullOrWhiteSpace(value))
            {
                throw new ArgumentException(
                    "Производитель не может быть пустым.",
                    nameof(value));
            }

            _manufacturer = value.Trim();
        }
    }

    /// <summary>
    /// Цена товара.
    /// </summary>
    public decimal Price
    {
        get => _price;
        set
        {
            if (value < 0)
            {
                throw new ArgumentOutOfRangeException(
                    nameof(value),
                    "Цена не может быть отрицательной.");
            }

            _price = value;
        }
    }

    /// <summary>
    /// Дата производства.
    /// </summary>
    public DateTime ProductionDate { get; set; }

    /// <summary>
    /// Срок годности в днях.
    /// </summary>
    public int ShelfLifeDays
    {
        get => _shelfLifeDays;
        set
        {
            if (value <= 0)
            {
                throw new ArgumentOutOfRangeException(
                    nameof(value),
                    "Срок годности должен быть больше нуля.");
            }

            _shelfLifeDays = value;
        }
    }

    /// <summary>
    /// Дата, до которой товар годен.
    /// </summary>
    public DateTime ExpirationDate => ProductionDate.AddDays(_shelfLifeDays);

    /// <summary>
    /// Проверяет, просрочен ли товар на указанную дату.
    /// </summary>
    /// <param name="date">Дата проверки.</param>
    /// <returns>true, если срок годности истек.</returns>
    public bool IsExpired(DateTime date) => date.Date > ExpirationDate.Date;

    /// <summary>
    /// Строковое представление товара.
    /// </summary>
    public override string ToString()
    {
        return $"Товар: {Name}, производитель: {Manufacturer}, " +
            $"цена: {Price:F2}, произведен: {ProductionDate:dd.MM.yyyy}, " +
            $"годен до: {ExpirationDate:dd.MM.yyyy}";
    }
}
