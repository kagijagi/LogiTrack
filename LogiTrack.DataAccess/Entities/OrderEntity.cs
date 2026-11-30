namespace LogiTrack.DataAccess.Entities;

public class OrderEntity
{
    public int OrderId { get; set; }
    public required string CustomerName { get; set; }
    public DateTime DatePlaced { get; set; }
    public List<InventoryItemEntity> Items { get; set; } = [];
}
