using System.Net;
using System.Text;
using System.Text.Json.Serialization;
using System.Threading.RateLimiting;
using MediCare.API.Hubs;
using MediCare.API.HealthChecks;
using MediCare.API.Middleware;
using MediCare.API.Security;
using MediCare.API.Services;
using MediCare.Data;
using MediCare.Data.Repositories;
using MediCare.Data.Seeding;
using MediCare.Services.Enums;
using MediCare.Services.Implementations;
using MediCare.Services.Interfaces;
using MediCare.Services.Security;
using MediCare.Services.Services;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Diagnostics.HealthChecks;
using Microsoft.AspNetCore.HttpOverrides;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using Microsoft.IdentityModel.Tokens;
using Microsoft.OpenApi;

var builder = WebApplication.CreateBuilder(args);

#region Controllers & JSON

builder.Services.AddControllers()
    .AddJsonOptions(options =>
    {
        options.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter());
    });

#endregion

#region Swagger

builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(options =>
{
    options.SwaggerDoc("v1", new OpenApiInfo { Title = "MediCare API", Version = "v1" });

    options.AddSecurityDefinition("Bearer", new OpenApiSecurityScheme
    {
        Name = "Authorization",
        In = ParameterLocation.Header,
        Type = SecuritySchemeType.Http,
        Scheme = "bearer",
        BearerFormat = "JWT",
        Description = "Log in, then paste the token here (without the word Bearer)."
    });

    options.AddSecurityRequirement(document => new OpenApiSecurityRequirement
    {
        [new OpenApiSecuritySchemeReference("Bearer", document)] = []
    });
});

#endregion

#region SignalR & CORS

builder.Services.AddSignalR();

string[] allowedOrigins = builder.Configuration
    .GetSection("Cors:AllowedOrigins")
    .Get<string[]>() ?? [];

builder.Services.AddCors(options =>
{
    options.AddPolicy("MvcClient", policy =>
    {
        policy.WithOrigins(allowedOrigins)
            .AllowAnyHeader()
            .AllowAnyMethod()
            .AllowCredentials();
    });
});

#endregion

#region Database

string? connectionString = builder.Configuration.GetConnectionString("DefaultConnection");
if (string.IsNullOrWhiteSpace(connectionString))
{
    throw new InvalidOperationException(
        "Connection string 'DefaultConnection' is not configured. Use User Secrets or environment variables.");
}

builder.Services.AddDataLayer(
    connectionString,
    identity => identity.AddDefaultTokenProviders());

// Password reset tokens expire after one hour.
builder.Services.Configure<DataProtectionTokenProviderOptions>(options =>
{
    options.TokenLifespan = TimeSpan.FromHours(1);
});

#endregion

#region Services & Background Workers

builder.Services.AddScoped<IAuthService, AuthService>();
builder.Services.AddScoped<IAccountEmailSender, SmtpEmailSender>();

// Identity uses Data Protection to create the reset token.
// In production, point DataProtection:KeysPath at a persistent directory so
// reset tokens still work after a restart or on another instance.
string? dataProtectionKeysPath = builder.Configuration["DataProtection:KeysPath"];
IDataProtectionBuilder dataProtection = builder.Services.AddDataProtection();
if (!string.IsNullOrWhiteSpace(dataProtectionKeysPath))
{
    dataProtection.PersistKeysToFileSystem(new DirectoryInfo(dataProtectionKeysPath));
}
builder.Services.AddScoped<ITokenService, TokenService>();
builder.Services.AddScoped<INotificationService, NotificationService>();
builder.Services.AddScoped<IRealTimeNotifier, SignalRNotifier>();
builder.Services.AddScoped<IDoctorService, DoctorService>();
builder.Services.AddScoped<ISpecializationService, SpecializationService>();
builder.Services.AddScoped<IDoctorScheduleService, DoctorScheduleService>();
builder.Services.AddScoped<IReportRepository, ReportRepository>();
builder.Services.AddScoped<IReportService, ReportService>();
builder.Services.AddScoped<IDoctorVacationService, DoctorVacationService>();
builder.Services.AddScoped<IAvailabilityService, AvailabilityService>();
builder.Services.AddScoped<IAppointmentService, AppointmentService>();
builder.Services.AddScoped<IAdminRepository, AdminRepository>();
builder.Services.AddScoped<IAdminService, AdminService>();
builder.Services.AddScoped<IPatientService, PatientService>();
builder.Services.AddScoped<IPrescriptionService, PrescriptionService>();
builder.Services.AddScoped<IMedicalRecordService, MedicalRecordService>();

builder.Services.AddHostedService<AppointmentExpirationWorker>();

builder.Services.AddHealthChecks()
    .AddCheck<DatabaseHealthCheck>("database");
#endregion

#region Authentication & Authorization

string jwtKey = builder.Configuration["Jwt:SigningKey"] ?? string.Empty;
if (Encoding.UTF8.GetByteCount(jwtKey) < 32)
{
    throw new InvalidOperationException(
        "Jwt:SigningKey is missing or shorter than 32 bytes. Set it with User Secrets or an environment variable.");
}

builder.Services.AddAuthentication(options =>
{
    options.DefaultAuthenticateScheme = JwtBearerDefaults.AuthenticationScheme;
    options.DefaultChallengeScheme = JwtBearerDefaults.AuthenticationScheme;
    options.DefaultForbidScheme = JwtBearerDefaults.AuthenticationScheme;
    options.DefaultScheme = JwtBearerDefaults.AuthenticationScheme;
})
.AddJwtBearer(options =>
{
    options.TokenValidationParameters = new TokenValidationParameters
    {
        ValidateIssuer = true,
        ValidIssuer = builder.Configuration["Jwt:Issuer"],
        ValidateAudience = true,
        ValidAudience = builder.Configuration["Jwt:Audience"],
        ValidateIssuerSigningKey = true,
        IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtKey)),
        ValidateLifetime = true,
        ClockSkew = TimeSpan.Zero
    };

    options.Events = new JwtBearerEvents
    {
        OnMessageReceived = JwtTokenEvents.OnMessageReceived,
        OnTokenValidated = JwtTokenEvents.OnTokenValidated,
        OnChallenge = JwtTokenEvents.OnChallenge,
        OnForbidden = JwtTokenEvents.OnForbidden
    };
});

builder.Services.AddAuthorization(options =>
{
    options.AddPolicy("ApprovedDoctor", policy =>
    {
        policy.RequireRole(RoleNames.Doctor);
        policy.RequireClaim(
            AppClaimTypes.DoctorApprovalStatus,
            DoctorApprovalStatus.Approved.ToString());
    });

    // Clinical pages shared by patients, admins and doctors.
    // Patients and admins pass; a doctor must be approved.
    options.AddPolicy("ClinicalAccess", policy =>
    {
        policy.RequireAssertion(context =>
            context.User.IsInRole(RoleNames.Patient)
            || context.User.IsInRole(RoleNames.Admin)
            || (context.User.IsInRole(RoleNames.Doctor)
                && context.User.HasClaim(
                    AppClaimTypes.DoctorApprovalStatus,
                    DoctorApprovalStatus.Approved.ToString())));
    });

    // Staff-only clinical work. Admins keep access for support and auditing.
    options.AddPolicy("AdminOrApprovedDoctor", policy =>
    {
        policy.RequireAssertion(context =>
            context.User.IsInRole(RoleNames.Admin)
            || (context.User.IsInRole(RoleNames.Doctor)
                && context.User.HasClaim(
                    AppClaimTypes.DoctorApprovalStatus,
                    DoctorApprovalStatus.Approved.ToString())));
    });
});

#endregion

#region Rate Limiting

// Forwarded headers are ignored unless the operator explicitly enables them.
// The rate limiter uses Connection.RemoteIpAddress, so behind a reverse proxy
// this must be enabled for per-client limits to work.
bool forwardedHeadersEnabled =
    builder.Configuration.GetValue<bool>("Proxy:ForwardedHeaders:Enabled");

if (forwardedHeadersEnabled)
{
    string[] knownProxies = builder.Configuration
        .GetSection("Proxy:ForwardedHeaders:KnownProxies")
        .Get<string[]>() ?? [];

    builder.Services.Configure<ForwardedHeadersOptions>(options =>
    {
        options.ForwardedHeaders = ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto;
        options.ForwardLimit = 1;

        foreach (string value in knownProxies)
        {
            if (IPAddress.TryParse(value, out IPAddress? proxy))
            {
                options.KnownProxies.Add(proxy);
            }
        }
    });
}

builder.Services.AddRateLimiter(options =>
{
    options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;

    options.OnRejected = async (context, cancellationToken) =>
    {
        var problem = new ProblemDetails
        {
            Status = StatusCodes.Status429TooManyRequests,
            Title = "Too many requests",
            Detail = "Too many requests. Please wait a minute and try again."
        };
        problem.Extensions["traceId"] = context.HttpContext.TraceIdentifier;

        context.HttpContext.Response.StatusCode = StatusCodes.Status429TooManyRequests;
        await context.HttpContext.Response.WriteAsJsonAsync(problem, cancellationToken);
    };

    options.AddPolicy("login", httpContext =>
        RateLimitPartition.GetFixedWindowLimiter(
            httpContext.Connection.RemoteIpAddress?.ToString() ?? "unknown",
            _ => new FixedWindowRateLimiterOptions
            {
                PermitLimit = 10,
                Window = TimeSpan.FromMinutes(1),
                QueueLimit = 0
            }));
    // 5 requests per minute per IP for forgot + reset together
    options.AddPolicy("password-reset", httpContext =>
        RateLimitPartition.GetFixedWindowLimiter(
            httpContext.Connection.RemoteIpAddress?.ToString() ?? "unknown",
            _ => new FixedWindowRateLimiterOptions
            {
                PermitLimit = 5,
                Window = TimeSpan.FromMinutes(1),
                QueueLimit = 0
            }));
    // Patient and doctor registrations share this bucket. Registration is rare,
    // so 5 attempts per minute per IP is enough for a real person.
    options.AddPolicy("registration", httpContext =>
        RateLimitPartition.GetFixedWindowLimiter(
            httpContext.Connection.RemoteIpAddress?.ToString() ?? "unknown",
            _ => new FixedWindowRateLimiterOptions
            {
                PermitLimit = 5,
                Window = TimeSpan.FromMinutes(1),
                QueueLimit = 0
            }));
});

#endregion

var app = builder.Build();

// One clear startup warning instead of repeating it on every forgot-password request.
// The endpoint still returns 202 so callers cannot discover whether an email exists.
if (string.IsNullOrWhiteSpace(app.Configuration["Smtp:Username"])
    || string.IsNullOrWhiteSpace(app.Configuration["Smtp:Password"]))
{
    app.Logger.LogWarning(
        "SMTP is not configured. Password reset emails will not be sent. Set Smtp:Host, Smtp:Port, Smtp:Username, Smtp:Password and Smtp:SenderEmail (user-secrets or environment variables).");
}

if (forwardedHeadersEnabled)
{
    // Must run before UseRateLimiter so the limiter sees the real client address.
    app.UseForwardedHeaders();
}

#region Seed Data

using (var scope = app.Services.CreateScope())
{
    bool isDevelopment = app.Environment.IsDevelopment();
    bool isLocalDatabase = SeedConnection.IsLocal(connectionString);
    bool specializationsEnabled =
        !bool.TryParse(builder.Configuration["Seed:Specializations:Enabled"], out bool enabled)
        || enabled;

    // Apply pending migrations automatically, but only for a local Development
    // database. A shared or production database is never changed on startup.
    if (isDevelopment && isLocalDatabase && builder.Configuration.GetValue<bool>("Seed:ApplyMigrations"))
    {
        AppDbContext db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        await db.Database.MigrateAsync();
    }

    await scope.ServiceProvider.GetRequiredService<IdentitySeeder>().SeedAsync();
    if (specializationsEnabled)
    {
        await scope.ServiceProvider.GetRequiredService<SpecializationSeeder>().SeedAsync();
    }

    // Demo data is fake, local-only and opt-in.
    bool demoEnabled = builder.Configuration.GetValue<bool>("Seed:Demo:Enabled");
    if (isDevelopment && isLocalDatabase && demoEnabled)
    {
        await ActivatorUtilities.CreateInstance<DemoDataSeeder>(scope.ServiceProvider).SeedAsync();
    }
}

#endregion

app.UseMiddleware<ExceptionHandlingMiddleware>();

if (app.Environment.IsDevelopment())
{
    app.UseStaticFiles();
    app.UseSwagger();
    app.UseSwaggerUI(options =>
    {
        options.SwaggerEndpoint("/swagger/v1/swagger.json", "MediCare API v1");
        options.EnablePersistAuthorization();
    });
}

app.UseHttpsRedirection();
app.UseCors("MvcClient");
app.UseRateLimiter();
app.UseAuthentication();
app.UseAuthorization();

app.MapControllers();
app.MapHub<NotificationHub>("/hubs/notifications");

// Liveness does not touch the database. Readiness checks only the database
// connection and returns a plain healthy/unhealthy word, never details.
app.MapGet("/health", () => Results.Text("healthy", "text/plain"))
    .AllowAnonymous();

app.MapHealthChecks("/health/ready", new HealthCheckOptions
{
    Predicate = check => check.Name == "database",
    ResponseWriter = async (context, report) =>
    {
        context.Response.ContentType = "text/plain";
        string status = report.Status == HealthStatus.Healthy ? "healthy" : "unhealthy";
        await context.Response.WriteAsync(status);
    },
    ResultStatusCodes =
    {
        [HealthStatus.Healthy] = StatusCodes.Status200OK,
        [HealthStatus.Degraded] = StatusCodes.Status503ServiceUnavailable,
        [HealthStatus.Unhealthy] = StatusCodes.Status503ServiceUnavailable
    }
}).AllowAnonymous();

app.Run();

// Makes the top-level Program type visible to WebApplicationFactory in the integration tests.
public partial class Program
{
}
