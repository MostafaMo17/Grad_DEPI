using System.Globalization;
using MediCare.Web.Filters;
using MediCare.Web.Models;
using MediCare.Web.Services;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Mvc;


// Dates and numbers are rendered consistently, regardless of the host OS culture.
CultureInfo.DefaultThreadCurrentCulture = CultureInfo.GetCultureInfo("en-US");
CultureInfo.DefaultThreadCurrentUICulture = CultureInfo.GetCultureInfo("en-US");

var builder = WebApplication.CreateBuilder(args);

// MVC
builder.Services.AddControllersWithViews(options =>
{
    // Every POST form must carry an anti-forgery token.
    options.Filters.Add(new AutoValidateAntiforgeryTokenAttribute());

    // Turns 401 / 403 answers from the API into the appropriate web response.
    options.Filters.Add<ApiExceptionFilter>();
});

// The anti-forgery cookie is SameSite=Strict by default. Lax still blocks cross-site form posts
// but allows the first page opened from an email link (the token is still validated on every POST)
builder.Services.AddAntiforgery(options =>
{
    options.Cookie.SameSite = SameSiteMode.Lax;
});

// Cookie authentication and anti-forgery tokens use Data Protection.
// Set DataProtection:KeysPath in production to a persistent, shared directory.
string? dataProtectionKeysPath = builder.Configuration["DataProtection:KeysPath"];
IDataProtectionBuilder dataProtection = builder.Services.AddDataProtection();
if (!string.IsNullOrWhiteSpace(dataProtectionKeysPath))
{
    dataProtection.PersistKeysToFileSystem(new DirectoryInfo(dataProtectionKeysPath));
}

// The browser gets only a cookie that holds a random key. The real session,
// including the API JWT, stays in this server's memory.
builder.Services.AddMemoryCache();
builder.Services.AddHttpContextAccessor();
builder.Services.AddSingleton<ITicketStore, MemoryCacheTicketStore>();

builder.Services.AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme)
    .AddCookie(options =>
    {
        options.Cookie.Name = "MediCare.Auth";
        options.Cookie.HttpOnly = true;
        options.Cookie.SecurePolicy = CookieSecurePolicy.Always;
        options.Cookie.SameSite = SameSiteMode.Lax;
        options.SlidingExpiration = false;
        options.LoginPath = "/Account/Login";
        options.AccessDeniedPath = "/Account/AccessDenied";
    });

builder.Services.AddOptions<CookieAuthenticationOptions>(CookieAuthenticationDefaults.AuthenticationScheme)
    .Configure<ITicketStore>((options, ticketStore) =>
    {
        options.SessionStore = ticketStore;
    });

// A doctor account is created as Pending, so being in the Doctor role is not
// enough: doctor pages must also see an Approved status claim.
builder.Services.AddAuthorization(options =>
{
    options.AddPolicy("ApprovedDoctor", policy =>
    {
        policy.RequireRole(AppRoles.Doctor);
        policy.RequireClaim(AppClaims.DoctorApprovalStatus, DoctorApprovalStatuses.Approved);
    });

    // Pages shared by patients, admins and doctors (for example medical records).
    // Patients and admins pass; a doctor must be approved.
    options.AddPolicy("ClinicalAccess", policy =>
    {
        policy.RequireAssertion(context =>
            context.User.IsInRole(AppRoles.Patient)
            || context.User.IsInRole(AppRoles.Admin)
            || (context.User.IsInRole(AppRoles.Doctor)
                && context.User.HasClaim(AppClaims.DoctorApprovalStatus, DoctorApprovalStatuses.Approved)));
    });
});

string apiBaseUrl = builder.Configuration["Api:BaseUrl"]
    ?? throw new InvalidOperationException("Api:BaseUrl is not configured.");

builder.Services.AddTransient<BearerTokenHandler>();
builder.Services.AddTransient<ApiOutageHandler>();
builder.Services.AddHttpClient<MediCareApiClient>(client =>
{
    client.BaseAddress = new Uri(apiBaseUrl);
})
    .AddHttpMessageHandler<ApiOutageHandler>()
    .AddHttpMessageHandler<BearerTokenHandler>();

builder.Services.AddHttpClient<AdminApiClient>(client =>
{
    client.BaseAddress = new Uri(apiBaseUrl);
})
    .AddHttpMessageHandler<ApiOutageHandler>()
    .AddHttpMessageHandler<BearerTokenHandler>();

builder.Services.AddHttpClient<PatientApiClient>(client =>
{
    client.BaseAddress = new Uri(apiBaseUrl);
})
    .AddHttpMessageHandler<ApiOutageHandler>()
    .AddHttpMessageHandler<BearerTokenHandler>();

//Reports API
builder.Services.AddHttpClient<ReportsApiClient>(client =>
{
    client.BaseAddress = new Uri(apiBaseUrl);
})
    .AddHttpMessageHandler<ApiOutageHandler>()
    .AddHttpMessageHandler<BearerTokenHandler>();

builder.Services.AddHttpClient<PrescriptionApiClient>(client =>
{
    client.BaseAddress = new Uri(apiBaseUrl);
})
    .AddHttpMessageHandler<ApiOutageHandler>()
    .AddHttpMessageHandler<BearerTokenHandler>();

builder.Services.AddHttpClient<MedicalRecordApiClient>(client =>
{
    client.BaseAddress = new Uri(apiBaseUrl);
})
    .AddHttpMessageHandler<ApiOutageHandler>()
    .AddHttpMessageHandler<BearerTokenHandler>();

builder.Services.AddHttpClient<AppointmentApiClient>(client =>
{
    client.BaseAddress = new Uri(apiBaseUrl);
})
    .AddHttpMessageHandler<ApiOutageHandler>()
    .AddHttpMessageHandler<BearerTokenHandler>();
// Both the MVC authentication/notifications code and the doctor schedule
// controller use the same typed API client instance.
builder.Services.AddTransient<IMediCareApiClient>(serviceProvider =>
    serviceProvider.GetRequiredService<MediCareApiClient>());

// API HttpClient
builder.Services.AddHttpClient("MediCareAPI", client =>
{
    client.BaseAddress = new Uri(apiBaseUrl);
}).AddHttpMessageHandler<ApiOutageHandler>();

// Doctors API Client
builder.Services.AddScoped<MediCare.Web.Services.DoctorsApiClient>();

var app = builder.Build();

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseStaticFiles();
app.UseRouting();
app.UseAuthentication();
app.UseAuthorization();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}");

app.Run();