using Avalonia.Controls;
using Avalonia.Markup.Xaml;
using ToyStoreApp.ViewModels;

namespace ToyStoreApp.Views;

public partial class OrderEditWindow : Window
{
    public OrderEditWindow(int? orderId)
    {
        InitializeComponent();
        var vm = new OrderEditWindowViewModel(orderId);
        vm.OwnerWindow = this;
        DataContext = vm;
    }

    private void InitializeComponent()
    {
        AvaloniaXamlLoader.Load(this);
    }
}
