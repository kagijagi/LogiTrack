using LogiTrack.Core.Abstractions;
using LogiTrack.Core.Models;

namespace LogiTrack.Application.Services;

public class InventoryService(IInventoryItemRepository repository) : IInventoryService
{
    public Task<List<InventoryItem>> GetAllAsync(CancellationToken cancellationToken = default) =>
        repository.GetAllAsync(cancellationToken);

    public Task<InventoryItem?> GetByIdAsync(int id, CancellationToken cancellationToken = default) =>
        repository.GetByIdAsync(id, cancellationToken);

    public Task<int> CreateAsync(InventoryItem item, CancellationToken cancellationToken = default) =>
        repository.CreateAsync(item, cancellationToken);

    public Task<bool> UpdateAsync(InventoryItem item, CancellationToken cancellationToken = default) =>
        repository.UpdateAsync(item, cancellationToken);

    public Task<bool> DeleteAsync(int id, CancellationToken cancellationToken = default) =>
        repository.DeleteAsync(id, cancellationToken);
}
