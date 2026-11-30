using LogiTrack.DataAccess.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace LogiTrack.DataAccess.Configurations;

public class OrderConfiguration : IEntityTypeConfiguration<OrderEntity>
{
    public void Configure(EntityTypeBuilder<OrderEntity> builder)
    {
        builder.ToTable("Orders");
        builder.HasKey(order => order.OrderId);
        builder.Property(order => order.OrderId).ValueGeneratedOnAdd();
        builder.Property(order => order.CustomerName).IsRequired();
        builder.Property(order => order.DatePlaced).IsRequired();
        builder.HasMany(order => order.Items)
            .WithOne()
            .HasForeignKey(item => item.OrderId)
            .OnDelete(DeleteBehavior.SetNull);
    }
}
