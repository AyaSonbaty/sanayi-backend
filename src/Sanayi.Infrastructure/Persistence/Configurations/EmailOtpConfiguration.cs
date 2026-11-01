using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Sanayi.Domain.Entities;

namespace Sanayi.Infrastructure.Persistence.Configurations;

public class EmailOtpConfiguration : IEntityTypeConfiguration<EmailOtp>
{
    public void Configure(EntityTypeBuilder<EmailOtp> builder)
    {
        builder.ToTable("EmailOtps");
        builder.HasKey(o => o.Id);

        builder.Property(o => o.Purpose).HasConversion<string>().HasMaxLength(20);
        builder.Property(o => o.CodeHash).IsRequired().HasMaxLength(512);

        builder.HasIndex(o => new { o.UserId, o.Purpose, o.LastSentAt });

        builder.HasOne(o => o.User)
            .WithMany(u => u.EmailOtps)
            .HasForeignKey(o => o.UserId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
