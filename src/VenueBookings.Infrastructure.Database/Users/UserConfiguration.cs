using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using VenueBookings.Domain.Users;

namespace VenueBookings.Infrastructure.Database.Users;

public sealed class UserConfiguration : IEntityTypeConfiguration<User>
{
    public void Configure(EntityTypeBuilder<User> builder)
    {
        builder.ToTable("users");
        builder.HasKey(user => user.Id);
        builder.Property(user => user.Id).ValueGeneratedNever();
        builder.Property(user => user.Name).HasMaxLength(User.NameMaxLength).IsRequired();
        builder.Property(user => user.Email)
            .HasConversion(email => email.Value, value => EmailAddress.Parse(value))
            .HasMaxLength(EmailAddress.MaxLength)
            .IsRequired();
        builder.HasIndex(user => user.Email).IsUnique();
        builder.Property(user => user.PasswordHash).IsRequired();
    }
}
