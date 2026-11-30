using LogiTrack.Core.Abstractions;
using LogiTrack.Core.Models;
using LogiTrack.DataAccess.Entities;
using Microsoft.EntityFrameworkCore;

namespace LogiTrack.DataAccess.Repositories;

public class InventoryItemRepository(LogiTrackDbContext db) : IInventoryItemRepository
{
    public async Task<List<InventoryItem>> GetAllAsync(CancellationToken cancellationToken = default)
    {
        var entities = await db.InventoryItems.AsNoTracking().OrderBy(item => item.ItemId)
            .ToListAsync(cancellationToken);
        return entities.ConvertAll(ToModel);
    }

    public async Task<InventoryItem?> GetByIdAsync(int id, CancellationToken cancellationToken = default)
    {
        var entity = await db.InventoryItems.AsNoTracking()
            .SingleOrDefaultAsync(item => item.ItemId == id, cancellationToken);
        return entity is null ? null : ToModel(entity);
    }

    public async Task<int> CreateAsync(InventoryItem item, CancellationToken cancellationToken = default)
    {
        Validate(item);
        var entity = new InventoryItemEntity
        {
            Name = item.Name, Quantity = item.Quantity, Location = item.Location
        };
        db.InventoryItems.Add(entity);
        await db.SaveChangesAsync(cancellationToken);
        return entity.ItemId;
    }

    public async Task<bool> UpdateAsync(InventoryItem item, CancellationToken cancellationToken = default)
    {
        Validate(item);
        var updated = await db.InventoryItems.Where(row => row.ItemId == item.ItemId)
            .ExecuteUpdateAsync(set => set
                .SetProperty(row => row.Name, item.Name)
                .SetProperty(row => row.Quantity, item.Quantity)
                .SetProperty(row => row.Location, item.Location), cancellationToken);
        return updated == 1;
    }

    public async Task<bool> DeleteAsync(int id, CancellationToken cancellationToken = default)
    {
        var deleted = await db.InventoryItems.Where(item => item.ItemId == id)
            .ExecuteDeleteAsync(cancellationToken);
        return deleted == 1;
    }

    internal static InventoryItem ToModel(InventoryItemEntity entity) => new()
    {
        ItemId = entity.ItemId, Name = entity.Name, Quantity = entity.Quantity, Location = entity.Location
    };

    private static void Validate(InventoryItem item)
    {
        ArgumentNullException.ThrowIfNull(item);
        ArgumentException.ThrowIfNullOrWhiteSpace(item.Name);
        ArgumentException.ThrowIfNullOrWhiteSpace(item.Location);
    }
}
