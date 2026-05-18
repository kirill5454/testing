using Avalonia;
using Avalonia.Controls.ApplicationLifetimes;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using ToyStoreApp.Models;
using ToyStoreApp.Services;
using ToyStoreApp.Views;

namespace ToyStoreApp.ViewModels;

public partial class MainWindowViewModel : ViewModelBase
{
    public ProductsPageViewModel Products { get; } = new();
    public OrdersPageViewModel Orders { get; } = new();

    [ObservableProperty] private int _selectedTabIndex;

    public string UserInfo => SessionService.DisplayName;

    public bool ShowOrdersTab => SessionService.Role is UserRole.Manager or UserRole.Administrator;

    partial void OnSelectedTabIndexChanged(int value)
    {
        if (value == 0)
        {
            Products.Reload();
        }
        else if (value == 1)
        {
            Orders.Reload();
        }
    }

    public void OnOpened()
    {
        Products.Reload();
        if (ShowOrdersTab)
        {
            Orders.Reload();
        }
    }

    [RelayCommand]
    private void Logout()
    {
        if (Application.Current?.ApplicationLifetime is not IClassicDesktopStyleApplicationLifetime desktop)
        {
            return;
        }

        var current = desktop.MainWindow;
        SessionService.Logout();
        var login = new LoginWindow();
        desktop.MainWindow = login;
        login.Show();
        current?.Close();
    }
}
