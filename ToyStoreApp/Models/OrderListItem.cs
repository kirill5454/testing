namespace ToyStoreApp.Models;

public sealed class OrderListItem
{
    public int OrderId { get; init; }
    public string Article { get; init; } = string.Empty;
    public string ProductName { get; init; } = string.Empty;
    public string StatusName { get; init; } = string.Empty;
    public string PickupAddress { get; init; } = string.Empty;
    public DateTime OrderDate { get; init; }
    public DateTime? IssueDate { get; init; }
}
