namespace ProductsDemo;

/// <summary>
/// Товар со скидкой. Наследуется от <see cref="Product"/>.
/// </summary>
public class DiscountedProduct : Product
{
    private decimal _discountPercent;

    /// <summary>
    /// Создает товар со скидкой.
    /// </summary>
    /// <param name="name">Наименование.</param>
    /// <param name="manufacturer">Производитель.</param>
    /// <param name="price">Обычная цена.</param>
    /// <param name="productionDate">Дата производства.</param>
    /// <param name="shelfLifeDays">Срок годности в днях.</param>
    /// <param name="discountPercent">Размер скидки, от 0 до 100.</param>
    public DiscountedProduct(
        string name,
        string manufacturer,
        decimal price,
        DateTime productionDate,
        int shelfLifeDays,
        decimal discountPercent)
        : base(name, manufacturer, price, productionDate, shelfLifeDays)
    {
        DiscountPercent = discountPercent;
    }

    /// <summary>
    /// Размер скидки в процентах (от 0 до 100).
    /// </summary>
    public decimal DiscountPercent
    {
        get => _discountPercent;
        set
        {
            if (value < 0 || value > 100)
            {
                throw new ArgumentOutOfRangeException(
                    nameof(value),
                    "Скидка должна быть в диапазоне от 0 до 100%.");
            }

            _discountPercent = value;
        }
    }

    /// <summary>
    /// Акционная цена. Вычисляется от текущей цены, поэтому
    /// всегда соответствует актуальным значениям Price и DiscountPercent.
    /// </summary>
    public decimal PromoPrice =>
        decimal.Round(Price * (100 - _discountPercent) / 100, 2);

    /// <summary>
    /// Строковое представление товара со скидкой.
    /// </summary>
    public override string ToString()
    {
        return $"{base.ToString()}, скидка: {DiscountPercent}%, " +
            $"акционная цена: {PromoPrice:F2}";
    }
}
