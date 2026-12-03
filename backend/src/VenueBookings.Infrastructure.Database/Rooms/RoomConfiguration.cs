using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using VenueBookings.Domain.Rooms;

namespace VenueBookings.Infrastructure.Database.Rooms;

public sealed class RoomConfiguration : IEntityTypeConfiguration<RoomEntity>
{
    public void Configure(EntityTypeBuilder<RoomEntity> builder)
    {
        builder.ToTable("rooms");
        builder.HasKey(room => room.Id);
        builder.Property(room => room.Id).ValueGeneratedNever();
        builder.Property(room => room.Name).HasMaxLength(Room.NameMaxLength).IsRequired();
        builder.HasIndex(room => room.Name).IsUnique();
        builder.Property(room => room.Capacity).IsRequired();
    }
}
