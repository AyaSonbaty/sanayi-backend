using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Sanayi.Domain.Entities;

namespace Sanayi.Infrastructure.Persistence.Configurations;

public class WorkerProfileConfiguration : IEntityTypeConfiguration<WorkerProfile>
{
    public void Configure(EntityTypeBuilder<WorkerProfile> builder)
    {
        builder.ToTable("WorkerProfiles");

        // The profile shares its key with the user account: one profile per worker.
        builder.HasKey(w => w.UserId);
        builder.Property(w => w.UserId).ValueGeneratedNever();
        builder.HasOne(w => w.User)
            .WithOne(u => u.WorkerProfile)
            .HasForeignKey<WorkerProfile>(w => w.UserId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.Property(w => w.DisplayName).IsRequired().HasMaxLength(100);
        builder.Property(w => w.Bio).HasMaxLength(300);
        builder.Property(w => w.PhotoPath).HasMaxLength(260);
        builder.Property(w => w.AdminNote).HasMaxLength(500);
        builder.Property(w => w.RejectionReason).HasMaxLength(500);
        builder.Property(w => w.RatingAvg).HasPrecision(3, 2);
        builder.Property(w => w.VerificationStatus).HasConversion<string>().HasMaxLength(20);

        builder.HasIndex(w => w.VerificationStatus);
    }
}

public class WorkerCategoryConfiguration : IEntityTypeConfiguration<WorkerCategory>
{
    public void Configure(EntityTypeBuilder<WorkerCategory> builder)
    {
        builder.ToTable("WorkerCategories");
        builder.HasKey(x => new { x.WorkerId, x.CategoryId });

        builder.HasOne(x => x.Worker)
            .WithMany(w => w.Categories)
            .HasForeignKey(x => x.WorkerId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne(x => x.Category)
            .WithMany()
            .HasForeignKey(x => x.CategoryId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}

public class WorkerAreaConfiguration : IEntityTypeConfiguration<WorkerArea>
{
    public void Configure(EntityTypeBuilder<WorkerArea> builder)
    {
        builder.ToTable("WorkerAreas");
        builder.HasKey(x => new { x.WorkerId, x.AreaId });

        builder.HasOne(x => x.Worker)
            .WithMany(w => w.Areas)
            .HasForeignKey(x => x.WorkerId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne(x => x.Area)
            .WithMany()
            .HasForeignKey(x => x.AreaId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}

public class WorkerDocumentConfiguration : IEntityTypeConfiguration<WorkerDocument>
{
    public void Configure(EntityTypeBuilder<WorkerDocument> builder)
    {
        builder.ToTable("WorkerDocuments");
        builder.HasKey(d => d.Id);

        builder.Property(d => d.Type).HasConversion<string>().HasMaxLength(20);
        builder.Property(d => d.Status).HasConversion<string>().HasMaxLength(20);
        builder.Property(d => d.FilePath).IsRequired().HasMaxLength(260);
        builder.Property(d => d.OriginalName).IsRequired().HasMaxLength(255);
        builder.Property(d => d.ContentType).IsRequired().HasMaxLength(100);
        builder.Property(d => d.Note).HasMaxLength(300);

        builder.HasOne(d => d.Worker)
            .WithMany(w => w.Documents)
            .HasForeignKey(d => d.WorkerId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
