using LogiTrack.DataAccess.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace LogiTrack.DataAccess.Configurations;

public class InventoryItemConfiguration : IEntityTypeConfiguration<InventoryItemEntity>
{
    public void Configure(EntityTypeBuilder<InventoryItemEntity> builder)
    {
        builder.HasKey(item => item.ItemId);
        builder.Property(item => item.ItemId).ValueGeneratedOnAdd();
        builder.Property(item => item.Name).IsRequired();
        builder.Property(item => item.Location).IsRequired();
        builder.Property(item => item.Quantity).IsRequired();
        builder.ToTable("InventoryItems", table =>
            table.HasCheckConstraint("CK_InventoryItems_Quantity", "Quantity >= 0"));
    }
}
