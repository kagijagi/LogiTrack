using LogiTrack.Core.Abstractions;
using LogiTrack.Core.Models;
using LogiTrack.DataAccess.Entities;
using Microsoft.EntityFrameworkCore;

namespace LogiTrack.DataAccess.Repositories;

public class OrderRepository(LogiTrackDbContext db) : IOrderRepository
{
    private IQueryable<OrderEntity> OrdersWithItems => db.Orders.AsNoTracking()
        .Include(order => order.Items.OrderBy(item => item.ItemId));

    public async Task<List<Order>> GetAllAsync(CancellationToken cancellationToken = default)
    {
        var entities = await OrdersWithItems.OrderBy(order => order.OrderId).ToListAsync(cancellationToken);
        return entities.ConvertAll(ToModel);
    }

    public Task<List<OrderSummary>> GetSummariesAsync(CancellationToken cancellationToken = default) =>
        db.Orders.AsNoTracking()
            .OrderBy(order => order.OrderId)
            .Select(order => new OrderSummary(order.OrderId, order.CustomerName, order.DatePlaced))
            .ToListAsync(cancellationToken);

    public async Task<Order?> GetByIdAsync(int id, CancellationToken cancellationToken = default)
    {
        var entity = await OrdersWithItems.SingleOrDefaultAsync(order => order.OrderId == id, cancellationToken);
        return entity is null ? null : ToModel(entity);
    }

    public async Task<int> CreateAsync(Order order, CancellationToken cancellationToken = default)
    {
        var itemIds = GetItemIds(order);
        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
        var entity = new OrderEntity { CustomerName = order.CustomerName, DatePlaced = order.DatePlaced };
        db.Orders.Add(entity);
        try
        {
            await db.SaveChangesAsync(cancellationToken);
            await AssignItemsAsync(entity.OrderId, itemIds, cancellationToken);
            await transaction.CommitAsync(cancellationToken);
            return entity.OrderId;
        }
        finally
        {
            db.Entry(entity).State = EntityState.Detached;
        }
    }

    public async Task<bool> UpdateAsync(Order order, CancellationToken cancellationToken = default)
    {
        var itemIds = GetItemIds(order);
        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
        var updated = await db.Orders.Where(row => row.OrderId == order.OrderId)
            .ExecuteUpdateAsync(set => set
                .SetProperty(row => row.CustomerName, order.CustomerName)
                .SetProperty(row => row.DatePlaced, order.DatePlaced), cancellationToken);
        if (updated == 0)
            return false;

        await db.InventoryItems.Where(item => item.OrderId == order.OrderId && !itemIds.Contains(item.ItemId))
            .ExecuteUpdateAsync(set => set.SetProperty(item => item.OrderId, (int?)null), cancellationToken);
        await AssignItemsAsync(order.OrderId, itemIds, cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return true;
    }

    public async Task<bool> DeleteAsync(int id, CancellationToken cancellationToken = default)
    {
        var deleted = await db.Orders.Where(order => order.OrderId == id).ExecuteDeleteAsync(cancellationToken);
        return deleted == 1;
    }

    private async Task AssignItemsAsync(int orderId, int[] itemIds, CancellationToken cancellationToken)
    {
        if (itemIds.Length == 0)
            return;

        var assigned = await db.InventoryItems
            .Where(item => itemIds.Contains(item.ItemId) && (item.OrderId == null || item.OrderId == orderId))
            .ExecuteUpdateAsync(set => set.SetProperty(item => item.OrderId, orderId), cancellationToken);
        if (assigned != itemIds.Length)
        {
            var existing = await db.InventoryItems.CountAsync(item => itemIds.Contains(item.ItemId), cancellationToken);
            if (existing != itemIds.Length)
                throw new KeyNotFoundException("An inventory item does not exist.");

            throw new InventoryItemAssignmentException();
        }
    }

    private static int[] GetItemIds(Order order)
    {
        ArgumentNullException.ThrowIfNull(order);
        ArgumentException.ThrowIfNullOrWhiteSpace(order.CustomerName);
        ArgumentNullException.ThrowIfNull(order.Items);
        var ids = new HashSet<int>();
        foreach (var item in order.Items)
        {
            if (item is null || item.ItemId <= 0 || !ids.Add(item.ItemId))
                throw new ArgumentException("Each order item must have a unique, positive inventory ID.", nameof(order));
        }
        return ids.ToArray();
    }

    private static Order ToModel(OrderEntity entity) => new()
    {
        OrderId = entity.OrderId,
        CustomerName = entity.CustomerName,
        DatePlaced = entity.DatePlaced,
        Items = entity.Items.ConvertAll(InventoryItemRepository.ToModel)
    };
}
