using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using Sanayi.Application.Abstractions;
using Sanayi.Domain.Entities;
using Sanayi.Domain.Enums;

namespace Sanayi.Infrastructure.Persistence.Seed;

/// <summary>
/// Fills a fresh database. Safe to run on every start: each part only runs when its data is missing.
/// Passwords are never hard-coded: they come from configuration (dotnet user-secrets).
/// </summary>
public class DbSeeder
{
    private readonly SanayiDbContext _db;
    private readonly IPasswordHasher<User> _hasher;
    private readonly IClock _clock;
    private readonly IConfiguration _config;
    private readonly ILogger<DbSeeder> _log;

    public DbSeeder(
        SanayiDbContext db,
        IPasswordHasher<User> hasher,
        IClock clock,
        IConfiguration config,
        ILogger<DbSeeder> log)
    {
        _db = db;
        _hasher = hasher;
        _clock = clock;
        _config = config;
        _log = log;
    }

    public async Task SeedAsync(bool includeDemoData, CancellationToken ct = default)
    {
        await SeedCategoriesAsync(ct);
        await SeedAreasAsync(ct);
        await SeedAdminAsync(ct);

        if (includeDemoData)
            await SeedDemoUsersAsync(ct);
    }

    // ---------- Catalog ----------

    private async Task SeedCategoriesAsync(CancellationToken ct)
    {
        if (await _db.Categories.AnyAsync(ct)) return;

        // Fixed mapping from the design: category -> Material Symbols Rounded icon.
        var rows = new (string Ar, string En, string Icon)[]
        {
            ("سباكة", "Plumbing", "plumbing"),
            ("كهرباء", "Electrical", "bolt"),
            ("نجارة", "Carpentry", "carpenter"),
            ("نقاشة", "Painting", "format_paint"),
            ("صيانة تكييف", "AC Repair", "ac_unit"),
            ("صيانة أجهزة", "Appliance Repair", "home_repair_service"),
            ("تنظيف", "Cleaning", "cleaning_services"),
            ("أخرى", "Other", "more_horiz"),
        };

        for (var i = 0; i < rows.Length; i++)
        {
            _db.Categories.Add(new Category
            {
                NameAr = rows[i].Ar,
                NameEn = rows[i].En,
                IconName = rows[i].Icon,
                IsBase = true,
                IsActive = true,
                SortOrder = i + 1
            });
        }

        await _db.SaveChangesAsync(ct);
        _log.LogInformation("Seeded {Count} categories", rows.Length);
    }

    private async Task SeedAreasAsync(CancellationToken ct)
    {
        if (await _db.Areas.AnyAsync(ct)) return;

        var rows = new (string Ar, string En)[]
        {
            ("دمياط الجديدة", "New Damietta"),
            ("رأس البر", "Ras El Bar"),
            ("كفر سعد", "Kafr Saad"),
            ("فارسكور", "Faraskur"),
            ("الزرقا", "El Zarqa"),
            ("السرو", "El Sarw"),
            ("عزبة البرج", "Ezbet El Borg"),
            ("كفر البطيخ", "Kafr El Batikh"),
            ("الروضة", "El Rawda"),
            ("شطا", "Shata"),
            ("ميت أبو غالب", "Mit Abu Ghalib"),
            ("دمياط (المدينة)", "Damietta City"),
        };

        for (var i = 0; i < rows.Length; i++)
        {
            _db.Areas.Add(new Area
            {
                NameAr = rows[i].Ar,
                NameEn = rows[i].En,
                SortOrder = i + 1
            });
        }

        await _db.SaveChangesAsync(ct);
        _log.LogInformation("Seeded {Count} areas", rows.Length);
    }

    // ---------- Admin ----------

    private async Task SeedAdminAsync(CancellationToken ct)
    {
        var email = (_config["Seed:AdminEmail"] ?? "admin@sanayi.app").Trim().ToLowerInvariant();
        if (await _db.Users.AnyAsync(u => u.Email == email, ct)) return;

        var password = _config["Seed:AdminPassword"];
        if (string.IsNullOrWhiteSpace(password))
        {
            _log.LogWarning(
                "Admin account NOT created: set it with  dotnet user-secrets set \"Seed:AdminPassword\" \"<password>\"  (see README).");
            return;
        }

        var admin = new User
        {
            FullName = "إدارة صنايعي",
            Email = email.Trim().ToLowerInvariant(),
            Phone = null,
            Role = UserRole.Admin,
            EmailConfirmed = true,
            IsActive = true,
            CreatedAt = _clock.UtcNow
        };
        admin.PasswordHash = _hasher.HashPassword(admin, password);

        _db.Users.Add(admin);
        await _db.SaveChangesAsync(ct);
        _log.LogInformation("Seeded admin account {Email}", email);
    }

    // ---------- Demo users (Development only) ----------

    private async Task SeedDemoUsersAsync(CancellationToken ct)
    {
        var password = _config["Seed:DemoPassword"];
        if (string.IsNullOrWhiteSpace(password))
        {
            _log.LogWarning(
                "Demo users NOT created: set  dotnet user-secrets set \"Seed:DemoPassword\" \"<password>\"  (see README).");
            return;
        }

        if (await _db.Users.AnyAsync(u => u.Role != UserRole.Admin, ct)) return;

        var areas = await _db.Areas.ToDictionaryAsync(a => a.NameEn, ct);
        var categories = await _db.Categories.ToDictionaryAsync(c => c.NameEn, ct);
        var now = _clock.UtcNow;

        // Customer: Ahmed Hassan
        var customer = NewUser("أحمد حسن", "ahmed.hassan@sanayi.test", "+201012345678", UserRole.Customer, password, areas["New Damietta"].Id, now);
        _db.Users.Add(customer);

        // Approved worker: Mahmoud El-Shimy (plumbing + appliance repair, from 150 EGP, 8 years)
        var approved = NewUser("محمود الشيمي", "mahmoud.elshimy@sanayi.test", "+201123456789", UserRole.Worker, password, areas["Damietta City"].Id, now);
        approved.WorkerProfile = new WorkerProfile
        {
            DisplayName = "محمود الشيمي",
            Bio = "سباك وفني صيانة أجهزة منزلية بخبرة 8 سنوات في دمياط. شغل نضيف ومواعيد منظمة.",
            YearsExperience = 8,
            PriceFrom = 150,
            VerificationStatus = VerificationStatus.Approved,
            SubmittedAt = now.AddDays(-14),
            ReviewedAt = now.AddDays(-13),
            Categories =
            {
                new WorkerCategory { Category = categories["Plumbing"] },
                new WorkerCategory { Category = categories["Appliance Repair"] }
            },
            Areas =
            {
                new WorkerArea { Area = areas["Damietta City"] },
                new WorkerArea { Area = areas["New Damietta"] },
                new WorkerArea { Area = areas["Ezbet El Borg"] },
                new WorkerArea { Area = areas["Kafr Saad"] }
            }
        };
        _db.Users.Add(approved);

        // Worker still under review
        var pending = NewUser("خالد عبد الرحمن", "khaled.abdelrahman@sanayi.test", "+201234567890", UserRole.Worker, password, areas["Ras El Bar"].Id, now);
        pending.WorkerProfile = new WorkerProfile
        {
            DisplayName = "خالد عبد الرحمن",
            Bio = "فني كهرباء منزلية وتأسيس، خبرة 5 سنوات.",
            YearsExperience = 5,
            PriceFrom = 120,
            VerificationStatus = VerificationStatus.UnderReview,
            SubmittedAt = now.AddDays(-1),
            Categories = { new WorkerCategory { Category = categories["Electrical"] } },
            Areas =
            {
                new WorkerArea { Area = areas["Ras El Bar"] },
                new WorkerArea { Area = areas["Faraskur"] }
            }
        };
        _db.Users.Add(pending);

        await _db.SaveChangesAsync(ct);

        _log.LogInformation(
            "Demo accounts created. Sign in with their email and Seed:DemoPassword: {Emails}",
            string.Join(", ", new[] { customer.Email, approved.Email, pending.Email }));

        // Demo bookings in every status and reviews are added in phase 3, together with the booking code
        // that also writes their timeline events and notifications.
    }

    private User NewUser(string fullName, string email, string phone, UserRole role, string password, Guid areaId, DateTime now)
    {
        var user = new User
        {
            FullName = fullName,
            Email = email,          // @sanayi.test is a reserved, undeliverable domain: demo mail can never reach a stranger
            Phone = phone,
            Role = role,
            EmailConfirmed = true,  // demo accounts skip the email code so quick-login works offline
            AreaId = areaId,
            IsActive = true,
            CreatedAt = now
        };
        user.PasswordHash = _hasher.HashPassword(user, password);
        return user;
    }
}
