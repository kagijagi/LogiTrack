namespace LogiTrack.Core.Models;

public class InventoryItemAssignmentException() : InvalidOperationException("An inventory item belongs to another order.")
{
}
