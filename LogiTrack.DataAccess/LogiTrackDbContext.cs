using LogiTrack.DataAccess.Entities;
using Microsoft.EntityFrameworkCore;

namespace LogiTrack.DataAccess;

public class LogiTrackDbContext(DbContextOptions<LogiTrackDbContext> options) : DbContext(options)
{
    public DbSet<InventoryItemEntity> InventoryItems => Set<InventoryItemEntity>();
    public DbSet<OrderEntity> Orders => Set<OrderEntity>();

    protected override void OnModelCreating(ModelBuilder modelBuilder) =>
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(LogiTrackDbContext).Assembly);
}
