using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Sanayi.Domain.Entities;

namespace Sanayi.Infrastructure.Persistence.Configurations;

public class BookingConfiguration : IEntityTypeConfiguration<Booking>
{
    public void Configure(EntityTypeBuilder<Booking> builder)
    {
        builder.ToTable("Bookings");
        builder.HasKey(b => b.Id);

        builder.Property(b => b.Address).IsRequired().HasMaxLength(300);
        builder.Property(b => b.Description).IsRequired().HasMaxLength(500);
        builder.Property(b => b.RejectReason).HasMaxLength(300);
        builder.Property(b => b.CancelReason).HasMaxLength(300);
        builder.Property(b => b.Status).HasConversion<string>().HasMaxLength(20);
        builder.Property(b => b.RowVersion).IsRowVersion();

        builder.HasIndex(b => new { b.WorkerId, b.Status });
        builder.HasIndex(b => new { b.CustomerId, b.Status });

        // All booking relations are Restrict: bookings are history and are never deleted with their parents.
        // (It also avoids SQL Server "multiple cascade paths" errors, since Users reaches Bookings twice.)
        builder.HasOne(b => b.Customer)
            .WithMany()
            .HasForeignKey(b => b.CustomerId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(b => b.Worker)
            .WithMany()
            .HasForeignKey(b => b.WorkerId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(b => b.Category)
            .WithMany()
            .HasForeignKey(b => b.CategoryId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(b => b.Area)
            .WithMany()
            .HasForeignKey(b => b.AreaId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(b => b.CancelledByUser)
            .WithMany()
            .HasForeignKey(b => b.CancelledByUserId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}

public class BookingEventConfiguration : IEntityTypeConfiguration<BookingEvent>
{
    public void Configure(EntityTypeBuilder<BookingEvent> builder)
    {
        builder.ToTable("BookingEvents");
        builder.HasKey(e => e.Id);

        builder.Property(e => e.Type).HasConversion<string>().HasMaxLength(20);
        builder.Property(e => e.Note).HasMaxLength(300);
        builder.HasIndex(e => new { e.BookingId, e.CreatedAt });

        builder.HasOne(e => e.Booking)
            .WithMany(b => b.Events)
            .HasForeignKey(e => e.BookingId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne(e => e.ActorUser)
            .WithMany()
            .HasForeignKey(e => e.ActorUserId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}

public class BookingPhotoConfiguration : IEntityTypeConfiguration<BookingPhoto>
{
    public void Configure(EntityTypeBuilder<BookingPhoto> builder)
    {
        builder.ToTable("BookingPhotos");
        builder.HasKey(p => p.Id);

        builder.Property(p => p.FilePath).IsRequired().HasMaxLength(260);
        builder.Property(p => p.OriginalName).IsRequired().HasMaxLength(255);
        builder.Property(p => p.ContentType).IsRequired().HasMaxLength(100);
        builder.HasIndex(p => new { p.BookingId, p.CreatedAt });

        builder.HasOne(p => p.Booking)
            .WithMany(b => b.Photos)
            .HasForeignKey(p => p.BookingId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}

public class BookingReportConfiguration : IEntityTypeConfiguration<BookingReport>
{
    public void Configure(EntityTypeBuilder<BookingReport> builder)
    {
        builder.ToTable("BookingReports");
        builder.HasKey(r => r.Id);

        builder.Property(r => r.Message).IsRequired().HasMaxLength(500);

        builder.HasOne(r => r.Booking)
            .WithMany(b => b.Reports)
            .HasForeignKey(r => r.BookingId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne(r => r.ReporterUser)
            .WithMany()
            .HasForeignKey(r => r.ReporterUserId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
