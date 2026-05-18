using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Markup.Xaml;
using ToyStoreApp.Models;
using ToyStoreApp.ViewModels;

namespace ToyStoreApp.Views;

public partial class ProductsPage : UserControl
{
    public ProductsPage()
    {
        InitializeComponent();
        Loaded += (_, _) =>
        {
            if (DataContext is ProductsPageViewModel vm)
            {
                vm.OwnerWindow = TopLevel.GetTopLevel(this) as Window;
            }
        };
    }

    private void InitializeComponent()
    {
        AvaloniaXamlLoader.Load(this);
    }

    private void OnProductRowDoubleTapped(object? sender, TappedEventArgs e)
    {
        if (sender is not Border border || border.DataContext is not ProductListItem item)
        {
            return;
        }

        if (DataContext is ProductsPageViewModel vm)
        {
            vm.EditProductCommand.Execute(item);
        }
    }
}
