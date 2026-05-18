using System.Collections.ObjectModel;
using Avalonia.Controls;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using ToyStoreApp.Models;
using ToyStoreApp.Services;
using ToyStoreApp.Views;

namespace ToyStoreApp.ViewModels;

public partial class OrdersPageViewModel : ViewModelBase
{
    private readonly DatabaseService _database = AppServices.Database;

    public Window? OwnerWindow { get; set; }

    public ObservableCollection<OrderListItem> Items { get; } = new();

    [ObservableProperty] private OrderListItem? _selectedOrder;

    public bool IsAdmin => SessionService.Role == UserRole.Administrator;

    public void Reload()
    {
        Items.Clear();
        foreach (var row in _database.LoadOrders())
        {
            Items.Add(row);
        }
    }

    [RelayCommand]
    private async Task AddOrderAsync()
    {
        if (!IsAdmin || OwnerWindow is null)
        {
            return;
        }

        var window = new OrderEditWindow(orderId: null);
        await window.ShowDialog(OwnerWindow);
        Reload();
    }

    [RelayCommand]
    private async Task EditOrderAsync(OrderListItem? item)
    {
        if (!IsAdmin || OwnerWindow is null || item is null)
        {
            return;
        }

        var window = new OrderEditWindow(item.OrderId);
        await window.ShowDialog(OwnerWindow);
        Reload();
    }

    [RelayCommand]
    private async Task EditSelectedAsync()
    {
        if (SelectedOrder is null)
        {
            return;
        }

        await EditOrderAsync(SelectedOrder);
    }

    [RelayCommand]
    private async Task DeleteSelectedAsync()
    {
        if (!IsAdmin || OwnerWindow is null || SelectedOrder is null)
        {
            return;
        }

        var confirmed = await DialogService.ConfirmAsync(
            OwnerWindow,
            "Подтверждение удаления",
            $"Заказ №{SelectedOrder.OrderId} будет удалён без возможности восстановления. Продолжить?");
        if (!confirmed)
        {
            return;
        }

        try
        {
            _database.DeleteOrder(SelectedOrder.OrderId);
            Reload();
            await DialogService.ShowInfoAsync(OwnerWindow, "Готово", "Заказ удалён из базы данных.");
        }
        catch (Exception ex)
        {
            await DialogService.ShowErrorAsync(
                OwnerWindow,
                "Ошибка удаления",
                $"Не удалось удалить заказ.\n\nПодробности: {ex.Message}");
        }
    }
}
