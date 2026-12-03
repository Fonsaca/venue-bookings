using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using TaskManagement.Repository.Entities;

namespace TaskManagement.Infrastructure.Persistence.Configurations;

internal sealed class UserEntityConfiguration : IEntityTypeConfiguration<UserEntity>
{
    public void Configure(EntityTypeBuilder<UserEntity> builder)
    {
        builder.ToTable("users");
        builder.HasKey(user => user.Id);
        builder.Property(user => user.Id).ValueGeneratedNever();
        builder.Property(user => user.Name).HasMaxLength(150).IsRequired();
        builder.Property(user => user.Email).HasMaxLength(254).IsRequired();
        builder.HasIndex(user => user.Email).IsUnique();

        builder.HasData(
            new UserEntity { Id = SeedUsers.AliceId, Name = "Alice Smith", Email = "alice@example.com" },
            new UserEntity { Id = SeedUsers.BobId, Name = "Bob Jones", Email = "bob@example.com" });
    }
}
