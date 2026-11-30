using System.Globalization;

namespace LogiTrack.Core.Models;

public class Order
{
    public int OrderId { get; set; }
    public string CustomerName { get; set; } = string.Empty;
    public DateTime DatePlaced { get; set; }
    public List<InventoryItem> Items { get; set; } = [];

    public int AddItem(InventoryItem item)
    {
        ArgumentNullException.ThrowIfNull(item);
        Items.Add(item);
        return Items.Count;
    }

    public bool RemoveItem(int itemId)
    {
        var item = Items.Find(item => item.ItemId == itemId);
        return item is not null && Items.Remove(item);
    }

    public string GetOrderSummary() =>
        string.Create(CultureInfo.InvariantCulture, $"Order #{OrderId} for {CustomerName} | Items: {Items.Count} | Placed: {DatePlaced:M/d/yyyy}");
}
