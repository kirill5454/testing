using Avalonia.Controls;
using Avalonia.Markup.Xaml;
using ToyStoreApp.Services;
using ToyStoreApp.ViewModels;

namespace ToyStoreApp.Views;

public partial class ProductEditWindow : Window
{
    private static ProductEditWindow? _openInstance;

    public ProductEditWindow(int? productId)
    {
        InitializeComponent();
        var vm = new ProductEditWindowViewModel(productId);
        vm.OwnerWindow = this;
        DataContext = vm;
        Closed += (_, _) =>
        {
            try
            {
                vm.PreviewImage.Dispose();
            }
            catch
            {
                // игнорируем ошибки освобождения графического ресурса при закрытии окна
            }
        };
    }

    public static async Task TryShowAsync(Window owner, int? productId, Action refresh)
    {
        if (_openInstance is not null)
        {
            await DialogService.ShowWarningAsync(
                owner,
                "Окно уже открыто",
                "Завершите редактирование текущего товара, прежде чем открывать новое окно. Это ограничение предотвращает случайное изменение нескольких записей одновременно.");
            return;
        }

        var window = new ProductEditWindow(productId);
        _openInstance = window;
        try
        {
            await window.ShowDialog(owner);
        }
        finally
        {
            _openInstance = null;
            refresh();
        }
    }

    private void InitializeComponent()
    {
        AvaloniaXamlLoader.Load(this);
    }
}
