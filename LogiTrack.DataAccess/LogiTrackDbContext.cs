using LogiTrack.DataAccess.Entities;
using LogiTrack.DataAccess.Identity;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace LogiTrack.DataAccess;

public class LogiTrackDbContext(
    DbContextOptions<LogiTrackDbContext> options,
    IEntityTypeConfiguration<ApplicationUser> userConfiguration,
    IEntityTypeConfiguration<IdentityRole<Guid>> roleConfiguration)
    : IdentityDbContext<ApplicationUser, IdentityRole<Guid>, Guid>(options)
{
    public DbSet<InventoryItemEntity> InventoryItems => Set<InventoryItemEntity>();
    public DbSet<OrderEntity> Orders => Set<OrderEntity>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.ApplyConfigurationsFromAssembly(typeof(LogiTrackDbContext).Assembly);
        modelBuilder.ApplyConfiguration(userConfiguration);
        modelBuilder.ApplyConfiguration(roleConfiguration);
    }
}
