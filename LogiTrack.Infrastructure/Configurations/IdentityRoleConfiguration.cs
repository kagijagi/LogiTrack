using LogiTrack.Core.Models;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace LogiTrack.Infrastructure.Configurations;

public sealed class IdentityRoleConfiguration : IEntityTypeConfiguration<IdentityRole<Guid>>
{
    public void Configure(EntityTypeBuilder<IdentityRole<Guid>> builder)
    {
        builder.HasData(
            new
            {
                Id = Guid.Parse("86ebafeb-9913-4996-a1b7-b5b46848e42c"),
                Name = UserRoles.Manager,
                NormalizedName = "MANAGER",
                ConcurrencyStamp = "manager-v1"
            },
            new
            {
                Id = Guid.Parse("77f88049-a62a-43f8-baa9-7f35c2e1a551"),
                Name = UserRoles.Admin,
                NormalizedName = "ADMIN",
                ConcurrencyStamp = "admin-v1"
            });
    }
}
