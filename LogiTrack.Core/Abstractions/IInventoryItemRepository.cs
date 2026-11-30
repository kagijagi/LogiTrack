using LogiTrack.Core.Models;

namespace LogiTrack.Core.Abstractions;

public interface IInventoryItemRepository
{
    Task<List<InventoryItem>> GetAllAsync(CancellationToken cancellationToken = default);
    Task<InventoryItem?> GetByIdAsync(int id, CancellationToken cancellationToken = default);
    Task<int> CreateAsync(InventoryItem item, CancellationToken cancellationToken = default);
    Task<bool> UpdateAsync(InventoryItem item, CancellationToken cancellationToken = default);
    Task<bool> DeleteAsync(int id, CancellationToken cancellationToken = default);
}
