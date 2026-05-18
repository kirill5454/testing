using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Markup.Xaml;
using ToyStoreApp.Services;
using ToyStoreApp.Views;

namespace ToyStoreApp;

public partial class App : Application
{
    public override void Initialize()
    {
        AvaloniaXamlLoader.Load(this);
    }

    public override void OnFrameworkInitializationCompleted()
    {
        if (ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop)
        {
            try
            {
                AppServices.Initialize();
                desktop.MainWindow = new LoginWindow();
            }
            catch (Exception ex)
            {
                desktop.MainWindow = new Window
                {
                    Title = "Ошибка подключения к базе данных",
                    Width = 520,
                    Height = 260,
                    Content = new TextBlock
                    {
                        TextWrapping = Avalonia.Media.TextWrapping.Wrap,
                        Margin = new Thickness(16),
                        Text =
                            "Приложение не смогло подключиться к базе данных или файл базы отсутствует.\n\n" +
                            "Создайте базу данных PostgreSQL по инструкции в файле «БД_скрипт_и_инструкция.txt», проверьте строку подключения в appsettings.json, затем перезапустите программу.\n\n" +
                            $"Техническая информация: {ex.Message}"
                    }
                };
            }
        }

        base.OnFrameworkInitializationCompleted();
    }
}
