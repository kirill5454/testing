using Avalonia.Controls;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using ToyStoreApp.Services;
using ToyStoreApp.Views;

namespace ToyStoreApp.ViewModels;

public partial class LoginWindowViewModel : ViewModelBase
{
    public Window? WindowContext { get; set; }

    [ObservableProperty] private string _login = string.Empty;

    [ObservableProperty] private string _password = string.Empty;

    [RelayCommand]
    private async Task LoginAsync()
    {
        var window = WindowContext;
        if (window is null)
        {
            return;
        }

        if (string.IsNullOrWhiteSpace(Login) || string.IsNullOrWhiteSpace(Password))
        {
            await DialogService.ShowWarningAsync(
                window,
                "Неполные данные",
                "Введите логин и пароль. Если вы забыли учётные данные, обратитесь к администратору системы.");
            return;
        }

        try
        {
            var user = AppServices.Database.TryLogin(Login.Trim(), Password);
            if (user is null)
            {
                await DialogService.ShowErrorAsync(
                    window,
                    "Ошибка входа",
                    "Указанная пара логин/пароль не найдена в базе данных. Проверьте раскладку клавиатуры, регистр символов и повторите попытку.");
                return;
            }

            SessionService.CurrentUser = user;
            var main = new MainWindow();
            main.Show();
            window.Close();
        }
        catch (Exception ex)
        {
            await DialogService.ShowErrorAsync(
                window,
                "Ошибка подключения к базе данных",
                $"Не удалось выполнить вход из-за ошибки при обращении к базе данных.\n\nПодробности: {ex.Message}\n\nУбедитесь, что база PostgreSQL создана по инструкции (файл «БД_скрипт_и_инструкция.txt») и строка подключения в appsettings.json верна.");
        }
    }

    [RelayCommand]
    private void ContinueAsGuest()
    {
        var window = WindowContext;
        if (window is null)
        {
            return;
        }

        SessionService.Logout();
        var main = new MainWindow();
        main.Show();
        window.Close();
    }
}
