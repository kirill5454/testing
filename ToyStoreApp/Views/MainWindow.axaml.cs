using Avalonia.Controls;
using Avalonia.Markup.Xaml;
using ToyStoreApp.ViewModels;

namespace ToyStoreApp.Views;

public partial class MainWindow : Window
{
    public MainWindow()
    {
        InitializeComponent();
        var vm = new MainWindowViewModel();
        DataContext = vm;
        Opened += (_, _) =>
        {
            vm.Products.OwnerWindow = this;
            vm.Orders.OwnerWindow = this;
            vm.OnOpened();
        };
    }

    private void InitializeComponent()
    {
        AvaloniaXamlLoader.Load(this);
    }
}
