namespace LogiTrack.API.Contracts;

public record OrderDetailResponse(int OrderId, string CustomerName, DateTime DatePlaced, List<InventoryItemResponse> Items);
