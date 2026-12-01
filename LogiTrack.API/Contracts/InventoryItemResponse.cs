using LogiTrack.Core.Models;

namespace LogiTrack.API.Contracts;

public record InventoryItemResponse(int ItemId, string Name, int Quantity, string Location)
{
    public static InventoryItemResponse FromModel(InventoryItem item) =>
        new(item.ItemId, item.Name, item.Quantity, item.Location);
}
