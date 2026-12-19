using Microsoft.EntityFrameworkCore;
using Sanayi.Domain.Entities;

namespace Sanayi.Infrastructure.Persistence;

public class SanayiDbContext : DbContext
{
    public SanayiDbContext(DbContextOptions<SanayiDbContext> options) : base(options)
    {
    }

    public DbSet<User> Users => Set<User>();
    public DbSet<EmailOtp> EmailOtps => Set<EmailOtp>();
    public DbSet<RefreshToken> RefreshTokens => Set<RefreshToken>();
    public DbSet<Area> Areas => Set<Area>();
    public DbSet<Category> Categories => Set<Category>();
    public DbSet<WorkerProfile> WorkerProfiles => Set<WorkerProfile>();
    public DbSet<WorkerCategory> WorkerCategories => Set<WorkerCategory>();
    public DbSet<WorkerArea> WorkerAreas => Set<WorkerArea>();
    public DbSet<WorkerDocument> WorkerDocuments => Set<WorkerDocument>();
    public DbSet<Booking> Bookings => Set<Booking>();
    public DbSet<BookingEvent> BookingEvents => Set<BookingEvent>();
    public DbSet<BookingReport> BookingReports => Set<BookingReport>();
    public DbSet<BookingPhoto> BookingPhotos => Set<BookingPhoto>();
    public DbSet<Review> Reviews => Set<Review>();
    public DbSet<Notification> Notifications => Set<Notification>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        // Picks up every IEntityTypeConfiguration<T> in this assembly (Persistence/Configurations).
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(SanayiDbContext).Assembly);
    }
}
