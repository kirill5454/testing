using System.Collections.ObjectModel;
using Avalonia.Controls;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using ToyStoreApp.Models;
using ToyStoreApp.Services;
using ToyStoreApp.Views;

namespace ToyStoreApp.ViewModels;

public partial class OrderEditWindowViewModel : ViewModelBase
{
    private readonly DatabaseService _database = AppServices.Database;
    private readonly int? _existingOrderId;

    public Window? OwnerWindow { get; set; }

    public bool IsNew => !_existingOrderId.HasValue;

    public ObservableCollection<LookupItem> Products { get; } = new();
    public ObservableCollection<LookupItem> Statuses { get; } = new();

    [ObservableProperty] private int _orderId;

    [ObservableProperty] private LookupItem? _selectedProduct;

    [ObservableProperty] private LookupItem? _selectedStatus;

    [ObservableProperty] private string _pickupAddress = string.Empty;

    [ObservableProperty] private DateTimeOffset _orderDate = DateTimeOffset.Now;

    [ObservableProperty] private DateTimeOffset? _issueDate;

    public OrderEditWindowViewModel(int? orderId)
    {
        _existingOrderId = orderId;
        foreach (var p in _database.GetProductsForOrderForm())
        {
            Products.Add(p);
        }

        foreach (var s in _database.GetOrderStatuses())
        {
            Statuses.Add(s);
        }

        SelectedStatus = Statuses.FirstOrDefault();

        if (orderId.HasValue)
        {
            var dto = _database.GetOrderForEdit(orderId.Value);
            if (dto is null)
            {
                throw new InvalidOperationException("Заказ не найден в базе данных.");
            }

            OrderId = dto.OrderId;
            PickupAddress = dto.PickupAddress;
            OrderDate = new DateTimeOffset(dto.OrderDate);
            IssueDate = dto.IssueDate.HasValue ? new DateTimeOffset(dto.IssueDate.Value) : null;
            SelectedProduct = Products.FirstOrDefault(x => x.Id == dto.ProductId);
            SelectedStatus = Statuses.FirstOrDefault(x => x.Id == dto.StatusId) ?? SelectedStatus;
        }
        else
        {
            SelectedProduct = Products.FirstOrDefault();
        }
    }

    [RelayCommand]
    private async Task SaveAsync()
    {
        if (OwnerWindow is null)
        {
            return;
        }

        if (SelectedProduct is null || SelectedStatus is null)
        {
            await DialogService.ShowWarningAsync(
                OwnerWindow,
                "Неполные данные",
                "Выберите товар (артикул) и статус заказа из выпадающих списков.");
            return;
        }

        if (string.IsNullOrWhiteSpace(PickupAddress))
        {
            await DialogService.ShowWarningAsync(
                OwnerWindow,
                "Неполные данные",
                "Укажите адрес пункта выдачи. Поле не может быть пустым.");
            return;
        }

        try
        {
            var dto = new OrderEditDto
            {
                OrderId = OrderId,
                ProductId = SelectedProduct.Id,
                StatusId = SelectedStatus.Id,
                PickupAddress = PickupAddress.Trim(),
                OrderDate = OrderDate.DateTime,
                IssueDate = IssueDate?.DateTime
            };

            if (IsNew)
            {
                _database.InsertOrder(dto);
            }
            else
            {
                _database.UpdateOrder(dto);
            }

            await DialogService.ShowInfoAsync(OwnerWindow, "Сохранено", "Данные заказа записаны в базу данных.");
            CloseHost();
        }
        catch (Exception ex)
        {
            await DialogService.ShowErrorAsync(
                OwnerWindow,
                "Ошибка сохранения",
                $"Не удалось сохранить заказ.\n\nПодробности: {ex.Message}");
        }
    }

    [RelayCommand]
    private void Cancel()
    {
        CloseHost();
    }

    private void CloseHost()
    {
        if (OwnerWindow is OrderEditWindow w)
        {
            w.Close();
        }
    }
}
