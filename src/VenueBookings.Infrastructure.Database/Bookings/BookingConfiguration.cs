using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using VenueBookings.Domain.Bookings;
using VenueBookings.Domain.Users;
using VenueBookings.Infrastructure.Database.Users;

namespace VenueBookings.Infrastructure.Database.Bookings;

public sealed class BookingConfiguration : IEntityTypeConfiguration<BookingEntity>
{
    private const int _statusMaxLength = 20;

    public void Configure(EntityTypeBuilder<BookingEntity> builder)
    {
        builder.ToTable("bookings");
        builder.HasKey(booking => booking.Id);
        builder.Property(booking => booking.Id).ValueGeneratedNever();

        builder.HasOne<UserEntity>().WithMany().HasForeignKey(booking => booking.CoordinatorId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(booking => booking.Room).WithMany().HasForeignKey(booking => booking.RoomId).IsRequired().OnDelete(DeleteBehavior.Restrict);

        builder.Property(booking => booking.EventName).HasMaxLength(BookingForm.NameMaxLength).IsRequired();
        builder.Property(booking => booking.ClientName).HasMaxLength(BookingForm.NameMaxLength).IsRequired();
        builder.Property(booking => booking.ClientEmail).HasMaxLength(EmailAddress.MaxLength);
        builder.Property(booking => booking.Guests).IsRequired();
        builder.Property(booking => booking.Notes).HasMaxLength(BookingForm.NotesMaxLength);
        builder.Property(booking => booking.Status).HasMaxLength(_statusMaxLength).IsRequired();
        builder.Property(booking => booking.CreatedAt).IsRequired();
    }
}
