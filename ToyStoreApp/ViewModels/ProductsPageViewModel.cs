using System.Collections.ObjectModel;
using Avalonia.Controls;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using ToyStoreApp.Models;
using ToyStoreApp.Services;
using ToyStoreApp.Views;

namespace ToyStoreApp.ViewModels;

public partial class ProductsPageViewModel : ViewModelBase
{
    private readonly DatabaseService _database = AppServices.Database;

    public Window? OwnerWindow { get; set; }

    public ObservableCollection<ProductListItem> Items { get; } = new();

    public ObservableCollection<SupplierFilterOption> SupplierOptions { get; } = new();

    public ObservableCollection<SortOption> SortOptions { get; } = new();

    [ObservableProperty] private string _searchText = string.Empty;

    [ObservableProperty] private SupplierFilterOption? _selectedSupplierOption;

    [ObservableProperty] private SortOption? _selectedSortOption;

    [ObservableProperty] private ProductListItem? _selectedProduct;

    public bool IsAdvancedControlsVisible =>
        SessionService.Role is UserRole.Manager or UserRole.Administrator;

    public bool IsAdmin => SessionService.Role == UserRole.Administrator;

    public ProductsPageViewModel()
    {
        SupplierOptions.Add(new SupplierFilterOption { SupplierId = null, Title = "Все поставщики" });
        foreach (var supplier in _database.GetSuppliers())
        {
            SupplierOptions.Add(new SupplierFilterOption { SupplierId = supplier.Id, Title = supplier.Name });
        }

        SortOptions.Add(new SortOption { Mode = ProductSortMode.StockAscending, Title = "Количество на складе (по возрастанию)" });
        SortOptions.Add(new SortOption { Mode = ProductSortMode.StockDescending, Title = "Количество на складе (по убыванию)" });
        SortOptions.Add(new SortOption { Mode = ProductSortMode.PriceAscending, Title = "Цена (по возрастанию)" });
        SortOptions.Add(new SortOption { Mode = ProductSortMode.PriceDescending, Title = "Цена (по убыванию)" });

        SelectedSupplierOption = SupplierOptions[0];
        SelectedSortOption = SortOptions[0];
        Reload();
    }

    partial void OnSearchTextChanged(string value) => Reload();

    partial void OnSelectedSupplierOptionChanged(SupplierFilterOption? value) => Reload();

    partial void OnSelectedSortOptionChanged(SortOption? value) => Reload();

    public void Reload()
    {
        Items.Clear();
        IReadOnlyList<ProductListItem> rows;
        if (IsAdvancedControlsVisible)
        {
            var supplierId = SelectedSupplierOption?.SupplierId;
            var sort = SelectedSortOption?.Mode ?? ProductSortMode.StockAscending;
            rows = _database.LoadProductsAdvanced(SearchText, supplierId, sort);
        }
        else
        {
            rows = _database.LoadProductsSimple();
        }

        foreach (var row in rows)
        {
            Items.Add(row);
        }
    }

    [RelayCommand]
    private async Task AddProductAsync()
    {
        if (!IsAdmin || OwnerWindow is null)
        {
            return;
        }

        await ProductEditWindow.TryShowAsync(OwnerWindow, productId: null, Reload);
    }

    [RelayCommand]
    private async Task EditSelectedAsync()
    {
        if (!IsAdmin || OwnerWindow is null || SelectedProduct is null)
        {
            return;
        }

        await ProductEditWindow.TryShowAsync(OwnerWindow, SelectedProduct.ProductId, Reload);
    }

    [RelayCommand]
    private async Task EditProductAsync(ProductListItem? item)
    {
        if (!IsAdmin || OwnerWindow is null || item is null)
        {
            return;
        }

        await ProductEditWindow.TryShowAsync(OwnerWindow, item.ProductId, Reload);
    }

    [RelayCommand]
    private async Task DeleteSelectedAsync()
    {
        if (!IsAdmin || OwnerWindow is null || SelectedProduct is null)
        {
            return;
        }

        if (_database.IsProductReferencedInOrders(SelectedProduct.ProductId))
        {
            await DialogService.ShowWarningAsync(
                OwnerWindow,
                "Удаление запрещено",
                "Выбранный товар присутствует в одном или нескольких заказах. Сначала измените заказы, чтобы они не ссылались на этот товар, либо удалите соответствующие заказы (если это допустимо по регламенту).");
            return;
        }

        var confirmed = await DialogService.ConfirmAsync(
            OwnerWindow,
            "Подтверждение удаления",
            $"Товар «{SelectedProduct.Name}» будет удалён без возможности восстановления из базы данных. Продолжить?");
        if (!confirmed)
        {
            return;
        }

        try
        {
            var photo = SelectedProduct.PhotoPath;
            _database.DeleteProduct(SelectedProduct.ProductId);
            ImageStorageService.TryDeletePhysicalFile(photo);
            Reload();
            await DialogService.ShowInfoAsync(OwnerWindow, "Готово", "Товар удалён из базы данных.");
        }
        catch (Exception ex)
        {
            await DialogService.ShowErrorAsync(
                OwnerWindow,
                "Ошибка удаления",
                $"Не удалось удалить товар из-за ошибки базы данных.\n\nПодробности: {ex.Message}");
        }
    }
}
