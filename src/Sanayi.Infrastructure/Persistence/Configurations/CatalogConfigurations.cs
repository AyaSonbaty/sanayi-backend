using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Sanayi.Domain.Entities;

namespace Sanayi.Infrastructure.Persistence.Configurations;

public class AreaConfiguration : IEntityTypeConfiguration<Area>
{
    public void Configure(EntityTypeBuilder<Area> builder)
    {
        builder.ToTable("Areas");
        builder.HasKey(a => a.Id);
        builder.Property(a => a.NameAr).IsRequired().HasMaxLength(100);
        builder.Property(a => a.NameEn).IsRequired().HasMaxLength(100);
    }
}

public class CategoryConfiguration : IEntityTypeConfiguration<Category>
{
    public void Configure(EntityTypeBuilder<Category> builder)
    {
        builder.ToTable("Categories");
        builder.HasKey(c => c.Id);
        builder.Property(c => c.NameAr).IsRequired().HasMaxLength(60);
        builder.Property(c => c.NameEn).IsRequired().HasMaxLength(60);
        builder.Property(c => c.IconName).IsRequired().HasMaxLength(60);
    }
}
