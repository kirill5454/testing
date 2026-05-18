using Avalonia.Controls;
using Avalonia.Markup.Xaml;
using ToyStoreApp.ViewModels;

namespace ToyStoreApp.Views;

public partial class LoginWindow : Window
{
    public LoginWindow()
    {
        InitializeComponent();
        var vm = new LoginWindowViewModel();
        DataContext = vm;
        Opened += (_, _) => vm.WindowContext = this;
    }

    private void InitializeComponent()
    {
        AvaloniaXamlLoader.Load(this);
    }
}
