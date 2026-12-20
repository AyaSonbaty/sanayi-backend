using System.Threading.RateLimiting;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using Microsoft.OpenApi.Models;
using Sanayi.Api.Errors;
using Sanayi.Application.Common;
using Sanayi.Infrastructure;
using Sanayi.Infrastructure.Persistence;
using Sanayi.Infrastructure.Persistence.Seed;
using Sanayi.Infrastructure.Settings;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddInfrastructure(builder.Configuration);

builder.Services
    .AddControllers(options => options.Filters.Add<AppExceptionFilter>())
    .AddJsonOptions(o =>
    {
        // Enums travel as readable strings ("Pending"), property names as camelCase (default).
        o.JsonSerializerOptions.Converters.Add(new System.Text.Json.Serialization.JsonStringEnumConverter());
    });

// Every error is application/problem+json with a stable machine "code" (the app translates it).
builder.Services.AddProblemDetails(options =>
{
    options.CustomizeProblemDetails = ctx =>
    {
        if (ctx.ProblemDetails.Extensions.ContainsKey("code")) return;

        ctx.ProblemDetails.Extensions["code"] = ctx.ProblemDetails.Status switch
        {
            400 => ErrorCodes.ValidationFailed,
            401 => ErrorCodes.Unauthorized,
            403 => ErrorCodes.Forbidden,
            404 => ErrorCodes.NotFound,
            _ => ErrorCodes.ServerError
        };
    };
});

// Model-binding / validation failures use the same shape, with field errors in "errors".
builder.Services.Configure<ApiBehaviorOptions>(o =>
{
    o.InvalidModelStateResponseFactory = ctx =>
    {
        var problem = new ValidationProblemDetails(ctx.ModelState)
        {
            Status = StatusCodes.Status400BadRequest
        };
        problem.Extensions["code"] = ErrorCodes.ValidationFailed;
        return new BadRequestObjectResult(problem) { ContentTypes = { "application/problem+json" } };
    };
});

// ---- JWT sign-in ----
var jwt = builder.Configuration.GetSection(JwtOptions.SectionName).Get<JwtOptions>() ?? new JwtOptions();
var signingKey = jwt.CreateSigningKey(); // stops the app at startup with a clear message if Jwt:Key is missing

builder.Services
    .AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        options.MapInboundClaims = false; // keep the claim names exactly as in the token ("sub", "role")
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidIssuer = jwt.Issuer,
            ValidateAudience = true,
            ValidAudience = jwt.Audience,
            ValidateIssuerSigningKey = true,
            IssuerSigningKey = signingKey,
            ValidateLifetime = true,
            ClockSkew = TimeSpan.FromSeconds(30),
            NameClaimType = "sub",
            RoleClaimType = "role"
        };
    });
builder.Services.AddAuthorization();

// ---- Brute-force protection ----
// Every /api/v1/auth/* call (login, admin login, codes, reset, refresh) shares one budget per client address.
// Past it the answer is 429 with the stable code "too_many_requests" and a Retry-After header.
// Change the number with "RateLimiting:AuthPerMinute" in appsettings (default 20 a minute).
var authPerMinute = builder.Configuration.GetValue<int?>("RateLimiting:AuthPerMinute") ?? 20;

builder.Services.AddRateLimiter(options =>
{
    options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;

    options.GlobalLimiter = PartitionedRateLimiter.Create<HttpContext, string>(httpContext =>
    {
        if (!httpContext.Request.Path.StartsWithSegments("/api/v1/auth"))
            return RateLimitPartition.GetNoLimiter("other");

        var client = httpContext.Connection.RemoteIpAddress?.ToString() ?? "unknown";
        return RateLimitPartition.GetFixedWindowLimiter(client, _ => new FixedWindowRateLimiterOptions
        {
            PermitLimit = authPerMinute,
            Window = TimeSpan.FromMinutes(1),
            QueueLimit = 0,
            AutoReplenishment = true
        });
    });

    options.OnRejected = async (context, cancellationToken) =>
    {
        var response = context.HttpContext.Response;
        response.StatusCode = StatusCodes.Status429TooManyRequests;
        response.ContentType = "application/problem+json";

        var retryAfterSeconds = 60;
        if (context.Lease.TryGetMetadata(MetadataName.RetryAfter, out var retryAfter))
            retryAfterSeconds = Math.Max(1, (int)Math.Ceiling(retryAfter.TotalSeconds));

        response.Headers["Retry-After"] = retryAfterSeconds.ToString(System.Globalization.CultureInfo.InvariantCulture);
        await response.WriteAsync(
            "{\"status\":429,\"code\":\"" + ErrorCodes.TooManyRequests + "\",\"retryAfterSeconds\":" + retryAfterSeconds + "}",
            cancellationToken);
    };
});

builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(options =>
{
    // The "Authorize" button in Swagger: paste the accessToken only (no "Bearer" prefix).
    options.AddSecurityDefinition("Bearer", new OpenApiSecurityScheme
    {
        Name = "Authorization",
        Description = "Paste the accessToken only.",
        In = ParameterLocation.Header,
        Type = SecuritySchemeType.Http,
        Scheme = "bearer",
        BearerFormat = "JWT"
    });
    options.AddSecurityRequirement(new OpenApiSecurityRequirement
    {
        {
            new OpenApiSecurityScheme
            {
                Reference = new OpenApiReference { Type = ReferenceType.SecurityScheme, Id = "Bearer" }
            },
            Array.Empty<string>()
        }
    });
});

var app = builder.Build();

// Development: always create/upgrade the database and seed demo data.
// Hosted: only when the host sets Database__AutoMigrate=true.
// That creates the tables and the base data (admin, categories, areas), never demo data.
var autoMigrate = app.Configuration.GetValue<bool>("Database:AutoMigrate");
if (app.Environment.IsDevelopment() || autoMigrate)
{
    using var scope = app.Services.CreateScope();
    var db = scope.ServiceProvider.GetRequiredService<SanayiDbContext>();
    await db.Database.MigrateAsync();
    await scope.ServiceProvider.GetRequiredService<DbSeeder>()
        .SeedAsync(includeDemoData: app.Environment.IsDevelopment());
}

app.UseExceptionHandler();
app.UseStatusCodePages();

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

// No HTTPS redirection in v1: the app talks to http://10.0.2.2:5000 (emulator) or the laptop's LAN IP.
app.UseRateLimiter();
app.UseAuthentication();
app.UseAuthorization();
app.MapControllers();

app.Run();