namespace LogiTrack.Core.Models;

public class InventoryItem
{
    private int quantity;

    public int ItemId { get; set; }
    public string Name { get; set; } = string.Empty;
    public int Quantity
    {
        get => quantity;
        set
        {
            ArgumentOutOfRangeException.ThrowIfNegative(value);
            quantity = value;
        }
    }
    public string Location { get; set; } = string.Empty;

    public void DisplayInfo() =>
        Console.WriteLine($"Item: {Name} | Quantity: {Quantity} | Location: {Location}");
}
