using ToyStoreApp.Services;

namespace ToyStoreApp.ViewModels;

public sealed class SupplierFilterOption
{
    public int? SupplierId { get; init; }
    public string Title { get; init; } = string.Empty;

    public override string ToString() => Title;
}

public sealed class SortOption
{
    public ProductSortMode Mode { get; init; }
    public string Title { get; init; } = string.Empty;

    public override string ToString() => Title;
}
