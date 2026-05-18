using Avalonia.Controls;
using Avalonia.Media.Imaging;
using Avalonia.Platform.Storage;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Npgsql;
using ToyStoreApp.Models;
using ToyStoreApp.Services;
using ToyStoreApp.Views;

namespace ToyStoreApp.ViewModels;

public partial class ProductEditWindowViewModel : ViewModelBase
{
    private readonly DatabaseService _database = AppServices.Database;
    private readonly int? _existingProductId;
    private string? _oldPhotoPathFromDb;
    private string? _pendingImageSourcePath;

    public Window? OwnerWindow { get; set; }

    public bool IsNew => !_existingProductId.HasValue;

    public ObservableCollection<LookupItem> Categories { get; } = new();
    public ObservableCollection<LookupItem> Manufacturers { get; } = new();
    public ObservableCollection<LookupItem> Suppliers { get; } = new();
    public ObservableCollection<LookupItem> Units { get; } = new();

    [ObservableProperty] private int _productId;

    [ObservableProperty] private string _article = string.Empty;

    [ObservableProperty] private string _name = string.Empty;

    [ObservableProperty] private LookupItem? _selectedCategory;

    [ObservableProperty] private string _description = string.Empty;

    [ObservableProperty] private LookupItem? _selectedManufacturer;

    [ObservableProperty] private LookupItem? _selectedSupplier;

    [ObservableProperty] private decimal _price;

    [ObservableProperty] private LookupItem? _selectedUnit;

    [ObservableProperty] private int _stockQuantity;

    [ObservableProperty] private decimal _discountPercent;

    [ObservableProperty] private Bitmap _previewImage = ProductImageLoader.LoadPlaceholder();

    public ProductEditWindowViewModel(int? productId)
    {
        _existingProductId = productId;

        foreach (var c in _database.GetCategories())
        {
            Categories.Add(c);
        }

        foreach (var m in _database.GetManufacturers())
        {
            Manufacturers.Add(m);
        }

        foreach (var s in _database.GetSuppliers())
        {
            Suppliers.Add(s);
        }

        foreach (var u in _database.GetUnits())
        {
            Units.Add(u);
        }

        SelectedCategory = Categories.FirstOrDefault();
        SelectedManufacturer = Manufacturers.FirstOrDefault();
        SelectedSupplier = Suppliers.FirstOrDefault();
        SelectedUnit = Units.FirstOrDefault();

        if (productId.HasValue)
        {
            var dto = _database.GetProductForEdit(productId.Value);
            if (dto is null)
            {
                throw new InvalidOperationException("Товар не найден в базе данных.");
            }

            ProductId = dto.ProductId;
            Article = dto.Article;
            Name = dto.Name;
            Description = dto.Description;
            Price = dto.Price;
            StockQuantity = dto.StockQuantity;
            DiscountPercent = dto.DiscountPercent;
            _oldPhotoPathFromDb = dto.PhotoPath;
            SelectedCategory = Categories.FirstOrDefault(x => x.Id == dto.CategoryId) ?? SelectedCategory;
            SelectedManufacturer = Manufacturers.FirstOrDefault(x => x.Id == dto.ManufacturerId) ?? SelectedManufacturer;
            SelectedSupplier = Suppliers.FirstOrDefault(x => x.Id == dto.SupplierId) ?? SelectedSupplier;
            SelectedUnit = Units.FirstOrDefault(x => x.Id == dto.UnitId) ?? SelectedUnit;
            PreviewImage = ProductImageLoader.LoadForProduct(dto.PhotoPath);
        }
    }

    [RelayCommand]
    private async Task BrowseImageAsync()
    {
        if (OwnerWindow is null)
        {
            return;
        }

        var options = new FilePickerOpenOptions
        {
            Title = "Выберите изображение товара",
            AllowMultiple = false,
            FileTypeFilter =
            [
                new FilePickerFileType("Изображения") { Patterns = ["*.png", "*.jpg", "*.jpeg", "*.webp"] }
            ]
        };

        var result = await OwnerWindow.StorageProvider.OpenFilePickerAsync(options);
        var file = result.FirstOrDefault();
        if (file is null)
        {
            return;
        }

        var path = file.TryGetLocalPath();
        if (string.IsNullOrEmpty(path) || !File.Exists(path))
        {
            await DialogService.ShowWarningAsync(
                OwnerWindow,
                "Файл недоступен",
                "Не удалось получить локальный путь к выбранному файлу. Выберите файл с диска (не из облачного хранилища без локальной копии).");
            return;
        }

        try
        {
            _pendingImageSourcePath = path;
            var old = PreviewImage;
            PreviewImage = new Bitmap(path);
            old.Dispose();
        }
        catch (Exception ex)
        {
            await DialogService.ShowErrorAsync(
                OwnerWindow,
                "Ошибка изображения",
                $"Не удалось открыть выбранный файл.\n\nПодробности: {ex.Message}\n\nВыберите файл формата PNG или JPEG.");
        }
    }

    [RelayCommand]
    private async Task SaveAsync()
    {
        if (OwnerWindow is null)
        {
            return;
        }

        if (SelectedCategory is null || SelectedManufacturer is null || SelectedSupplier is null || SelectedUnit is null)
        {
            await DialogService.ShowWarningAsync(
                OwnerWindow,
                "Неполные данные",
                "Заполните все списки: категория, производитель, поставщик и единица измерения.");
            return;
        }

        if (string.IsNullOrWhiteSpace(Article) || string.IsNullOrWhiteSpace(Name))
        {
            await DialogService.ShowWarningAsync(
                OwnerWindow,
                "Неполные данные",
                "Укажите артикул и наименование товара. Эти поля обязательны для сохранения.");
            return;
        }

        if (Price < 0)
        {
            await DialogService.ShowWarningAsync(
                OwnerWindow,
                "Некорректная цена",
                "Цена не может быть отрицательной. Введите неотрицательное число (допускаются копейки).");
            return;
        }

        if (StockQuantity < 0)
        {
            await DialogService.ShowWarningAsync(
                OwnerWindow,
                "Некорректное количество",
                "Количество на складе не может быть отрицательным. Введите целое число 0 или больше.");
            return;
        }

        if (DiscountPercent < 0 || DiscountPercent > 100)
        {
            await DialogService.ShowWarningAsync(
                OwnerWindow,
                "Некорректная скидка",
                "Действующая скидка должна быть в диапазоне от 0 до 100 процентов.");
            return;
        }

        var hadPendingImage = !string.IsNullOrWhiteSpace(_pendingImageSourcePath);
        var dto = BuildDto();

        try
        {
            if (IsNew)
            {
                dto.PhotoPath = null;
                ProductId = _database.InsertProduct(dto);
            }
            else if (!hadPendingImage)
            {
                _database.UpdateProduct(dto);
            }

            if (hadPendingImage)
            {
                await CommitPendingImageAsync();
            }

            await DialogService.ShowInfoAsync(
                OwnerWindow,
                "Сохранено",
                IsNew ? "Новый товар добавлен в базу данных." : "Изменения товара записаны в базу данных.");

            CloseHost();
        }
        catch (PostgresException ex) when (ex.SqlState == "23505")
        {
            await DialogService.ShowWarningAsync(
                OwnerWindow,
                "Дублирование артикула",
                "Товар с таким артикулом уже существует. Укажите уникальный артикул и повторите сохранение.");
        }
        catch (Exception ex)
        {
            await DialogService.ShowErrorAsync(
                OwnerWindow,
                "Ошибка сохранения",
                $"Не удалось сохранить товар.\n\nПодробности: {ex.Message}");
        }
    }

    private ProductEditDto BuildDto() => new()
    {
        ProductId = ProductId,
        Article = Article.Trim(),
        Name = Name.Trim(),
        CategoryId = SelectedCategory!.Id,
        Description = Description.Trim(),
        ManufacturerId = SelectedManufacturer!.Id,
        SupplierId = SelectedSupplier!.Id,
        Price = Price,
        UnitId = SelectedUnit!.Id,
        StockQuantity = StockQuantity,
        DiscountPercent = DiscountPercent,
        PhotoPath = _oldPhotoPathFromDb
    };

    private async Task CommitPendingImageAsync()
    {
        if (string.IsNullOrWhiteSpace(_pendingImageSourcePath) || OwnerWindow is null)
        {
            return;
        }

        try
        {
            var previous = _oldPhotoPathFromDb;
            var relative = ImageStorageService.SaveProductImage(_pendingImageSourcePath, ProductId);
            if (!string.IsNullOrWhiteSpace(previous) &&
                !string.Equals(previous, relative, StringComparison.OrdinalIgnoreCase))
            {
                ImageStorageService.TryDeletePhysicalFile(previous);
            }

            _oldPhotoPathFromDb = relative;
            _database.UpdateProduct(BuildDto());
            _pendingImageSourcePath = null;
        }
        catch (Exception ex)
        {
            await DialogService.ShowErrorAsync(
                OwnerWindow,
                "Ошибка изображения",
                $"Основные данные сохранены, но изображение не удалось записать.\n\nПодробности: {ex.Message}");
        }
    }

    [RelayCommand]
    private void Cancel()
    {
        CloseHost();
    }

    private void CloseHost()
    {
        if (OwnerWindow is ProductEditWindow w)
        {
            w.Close();
        }
    }
}
