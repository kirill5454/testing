using Avalonia.Media;

namespace ToyStoreApp.Models;

/// <summary>
/// Строка каталога товаров для отображения в списке (данные + оформление по заданию).
/// </summary>
public sealed class ProductListItem
{
    public int ProductId { get; init; }
    public string Article { get; init; } = string.Empty;
    public string Name { get; init; } = string.Empty;
    public string CategoryName { get; init; } = string.Empty;
    public string Description { get; init; } = string.Empty;
    public string ManufacturerName { get; init; } = string.Empty;
    public string SupplierName { get; init; } = string.Empty;
    public decimal Price { get; init; }
    public string UnitShortName { get; init; } = string.Empty;
    public int StockQuantity { get; init; }
    public decimal DiscountPercent { get; init; }
    public string? PhotoPath { get; init; }

    public bool HasDiscount => DiscountPercent > 0;

    public decimal FinalPrice => HasDiscount
        ? Math.Round(Price * (1 - DiscountPercent / 100m), 2, MidpointRounding.AwayFromZero)
        : Price;

    public bool IsOutOfStock => StockQuantity <= 0;

    public bool IsHighDiscount => DiscountPercent > 17m;

    public IBrush RowBackgroundBrush
    {
        get
        {
            if (IsOutOfStock)
                {
                    return new SolidColorBrush(Color.Parse("#ADD8E6"));
                }

            if (IsHighDiscount)
                {
                    return new SolidColorBrush(Color.Parse("#FFDEAD"));
                }

            return Brushes.Transparent;
        }
    }

    public string? ResolvedPhotoFullPath { get; set; }
}
