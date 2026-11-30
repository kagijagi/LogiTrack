namespace LogiTrack.DataAccess.Entities;

public class InventoryItemEntity
{
    public int ItemId { get; set; }
    public required string Name { get; set; }
    public int Quantity { get; set; }
    public required string Location { get; set; }
    public int? OrderId { get; set; }
}
