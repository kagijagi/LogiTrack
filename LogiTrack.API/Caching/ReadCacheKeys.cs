namespace LogiTrack.API.Caching;

public sealed class ReadCacheKeys
{
    public static readonly TimeSpan Lifetime = TimeSpan.FromSeconds(30);
    public static readonly TimeSpan OrderDetailsLifetime = TimeSpan.FromMinutes(5);

    private long inventoryVersion;
    private long orderSummariesVersion;
    private long orderDetailsVersion;

    // Capture the version before querying SQLite. A read overlapping a write
    // can then populate only its old key, which expires after the usual TTL.
    public object Inventory => (nameof(Inventory), Volatile.Read(ref inventoryVersion));
    public object OrderSummaries => (nameof(OrderSummaries), Volatile.Read(ref orderSummariesVersion));
    public object OrderDetails(int id) => (nameof(OrderDetails), Volatile.Read(ref orderDetailsVersion), id);

    public void InvalidateInventory() => Interlocked.Increment(ref inventoryVersion);
    public void InvalidateOrderSummaries() => Interlocked.Increment(ref orderSummariesVersion);
    public void InvalidateOrderDetails() => Interlocked.Increment(ref orderDetailsVersion);
}
