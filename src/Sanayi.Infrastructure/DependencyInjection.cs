using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Sanayi.Application.Abstractions;
using Sanayi.Application.Account;
using Sanayi.Application.Admin;
using Sanayi.Application.Auth;
using Sanayi.Application.Bookings;
using Sanayi.Application.Catalog;
using Sanayi.Application.Reviews;
using Sanayi.Application.Workers;
using Sanayi.Domain.Entities;
using Sanayi.Infrastructure.Persistence;
using Sanayi.Infrastructure.Persistence.Seed;
using Sanayi.Infrastructure.Services;
using Sanayi.Infrastructure.Settings;

namespace Sanayi.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(this IServiceCollection services, IConfiguration configuration)
    {
        var connectionString = configuration.GetConnectionString("DefaultConnection")
            ?? throw new InvalidOperationException(
                "Connection string 'DefaultConnection' is missing (see appsettings.Development.json).");

        services.AddDbContext<SanayiDbContext>(options => options.UseSqlServer(connectionString));

        services.AddSingleton<IClock, SystemClock>();
        services.AddSingleton<IPasswordHasher<User>, PasswordHasher<User>>();
        services.AddScoped<DbSeeder>();

        // Auth
        services.Configure<JwtOptions>(configuration.GetSection(JwtOptions.SectionName));
        services.Configure<SmtpOptions>(configuration.GetSection(SmtpOptions.SectionName));
        services.AddSingleton<ITokenService, TokenService>();
        services.AddScoped<OtpService>();
        services.AddScoped<IAuthService, AuthService>();

        // Catalog and workers
        services.AddScoped<ICatalogService, CatalogService>();
        services.AddScoped<IWorkerProfileService, WorkerProfileService>();

        // Discovery, bookings and notifications
        services.AddScoped<IDiscoveryService, DiscoveryService>();
        services.AddScoped<IBookingService, BookingService>();
        services.AddScoped<IBookingPhotoService, BookingPhotoService>();
        services.AddScoped<INotificationService, NotificationService>();

        // Reviews, account settings and category management
        services.AddScoped<IReviewService, ReviewService>();
        services.AddScoped<IAccountService, AccountService>();
        services.AddScoped<IAccountDeletionService, AccountDeletionService>();
        services.AddScoped<IAdminCategoryService, AdminCategoryService>();

        // Development helper behind POST /api/v1/dev/seed-demo (the endpoint answers 404 outside Development)
        services.AddScoped<DemoDataSeeder>();

        // Files, verification and admin review
        services.Configure<StorageOptions>(configuration.GetSection(StorageOptions.SectionName));
        services.AddSingleton<IFileStorage, LocalFileStorage>();
        services.AddScoped<IWorkerDocumentService, WorkerDocumentService>();
        services.AddScoped<IVerificationService, VerificationService>();
        services.AddScoped<IAdminVerificationService, AdminVerificationService>();
        services.AddScoped<IAdminModerationService, AdminModerationService>();

        // No SMTP host configured -> emails are only logged. With a host -> real email through MailKit.
        if (string.IsNullOrWhiteSpace(configuration["Smtp:Host"]))
            services.AddSingleton<IEmailSender, LogOnlyEmailSender>();
        else
            services.AddSingleton<IEmailSender, MailKitEmailSender>();

        return services;
    }
}
