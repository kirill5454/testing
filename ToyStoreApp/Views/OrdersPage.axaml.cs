using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Markup.Xaml;
using ToyStoreApp.Models;
using ToyStoreApp.ViewModels;

namespace ToyStoreApp.Views;

public partial class OrdersPage : UserControl
{
    public OrdersPage()
    {
        InitializeComponent();
        Loaded += (_, _) =>
        {
            if (DataContext is OrdersPageViewModel vm)
            {
                vm.OwnerWindow = TopLevel.GetTopLevel(this) as Window;
            }
        };
    }

    private void InitializeComponent()
    {
        AvaloniaXamlLoader.Load(this);
    }

    private void OnOrderRowDoubleTapped(object? sender, TappedEventArgs e)
    {
        if (sender is not Border border || border.DataContext is not OrderListItem item)
        {
            return;
        }

        if (DataContext is OrdersPageViewModel vm)
        {
            vm.EditOrderCommand.Execute(item);
        }
    }
}
