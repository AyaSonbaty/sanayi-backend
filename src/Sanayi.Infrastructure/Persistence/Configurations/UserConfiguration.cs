using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Sanayi.Domain.Entities;

namespace Sanayi.Infrastructure.Persistence.Configurations;

public class UserConfiguration : IEntityTypeConfiguration<User>
{
    public void Configure(EntityTypeBuilder<User> builder)
    {
        builder.ToTable("Users");
        builder.HasKey(u => u.Id);

        builder.Property(u => u.FullName).IsRequired().HasMaxLength(100);
        builder.Property(u => u.Email).IsRequired().HasMaxLength(256);
        builder.Property(u => u.Phone).HasMaxLength(20);
        builder.Property(u => u.PasswordHash).IsRequired().HasMaxLength(512);
        builder.Property(u => u.Role).HasConversion<string>().HasMaxLength(20);

        // Email is the login name: unique. (Phone is only contact data, so it is not unique.)
        builder.HasIndex(u => u.Email).IsUnique();

        builder.HasOne(u => u.Area)
            .WithMany()
            .HasForeignKey(u => u.AreaId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
