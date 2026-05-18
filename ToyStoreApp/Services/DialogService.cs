using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Platform.Storage;

namespace ToyStoreApp.Services;

/// <summary>
/// Простые модальные окна без сторонних пакетов (заголовок и обозначение типа сообщения).
/// </summary>
public static class DialogService
{
    public static Task ShowInfoAsync(Window owner, string title, string message) =>
        ShowAsync(owner, title, message, "i", Brushes.SteelBlue);

    public static Task ShowWarningAsync(Window owner, string title, string message) =>
        ShowAsync(owner, title, message, "!", Brushes.DarkOrange);

    public static Task ShowErrorAsync(Window owner, string title, string message) =>
        ShowAsync(owner, title, message, "!", Brushes.Firebrick);

    public static async Task<bool> ConfirmAsync(Window owner, string title, string message)
    {
        var dialog = new Window
        {
            Title = title,
            Width = 460,
            SizeToContent = SizeToContent.Height,
            WindowStartupLocation = WindowStartupLocation.CenterOwner,
            CanResize = false
        };

        var accepted = false;
        var root = new StackPanel { Margin = new Thickness(16), Spacing = 14 };
        var header = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 12 };
        header.Children.Add(new TextBlock { Text = "?", FontSize = 22, Foreground = Brushes.DarkOrange, VerticalAlignment = VerticalAlignment.Top });
        header.Children.Add(new TextBlock { Text = message, TextWrapping = TextWrapping.Wrap, VerticalAlignment = VerticalAlignment.Center });
        root.Children.Add(header);

        var row = new StackPanel
        {
            Orientation = Orientation.Horizontal,
            HorizontalAlignment = HorizontalAlignment.Right,
            Spacing = 10
        };
        var yes = new Button { Content = "Да", MinWidth = 88, IsDefault = true };
        var no = new Button { Content = "Нет", MinWidth = 88, IsCancel = true };
        yes.Click += (_, _) =>
        {
            accepted = true;
            dialog.Close();
        };
        no.Click += (_, _) =>
        {
            accepted = false;
            dialog.Close();
        };
        row.Children.Add(yes);
        row.Children.Add(no);
        root.Children.Add(row);

        dialog.Content = root;
        await dialog.ShowDialog(owner);
        return accepted;
    }

    private static async Task ShowAsync(Window owner, string title, string message, string symbol, IBrush symbolBrush)
    {
        var dialog = new Window
        {
            Title = title,
            Width = 460,
            SizeToContent = SizeToContent.Height,
            WindowStartupLocation = WindowStartupLocation.CenterOwner,
            CanResize = false
        };

        var root = new StackPanel { Margin = new Thickness(16), Spacing = 14 };
        var header = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 12 };
        header.Children.Add(new TextBlock { Text = symbol, FontSize = 22, Foreground = symbolBrush, VerticalAlignment = VerticalAlignment.Top });
        header.Children.Add(new TextBlock { Text = message, TextWrapping = TextWrapping.Wrap, VerticalAlignment = VerticalAlignment.Center });
        root.Children.Add(header);

        var ok = new Button { Content = "OK", HorizontalAlignment = HorizontalAlignment.Right, MinWidth = 96, IsDefault = true };
        ok.Click += (_, _) => dialog.Close();
        root.Children.Add(ok);

        dialog.Content = root;
        await dialog.ShowDialog(owner);
    }
}
