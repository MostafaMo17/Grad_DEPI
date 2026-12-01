
var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllersWithViews();

// Session Configuration
builder.Services.AddDistributedMemoryCache();

builder.Services.AddSession(options =>
{
    options.IdleTimeout = TimeSpan.FromMinutes(30);
    options.Cookie.HttpOnly = true;
    options.Cookie.IsEssential = true;
});

// API HttpClient
builder.Services.AddHttpClient("MediCareAPI", client =>
{
    client.BaseAddress = new Uri("https://localhost:7285/");
});

// Doctors API Client
builder.Services.AddScoped<MediCare.Web.Services.DoctorsApiClient>();

var app = builder.Build();

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseRouting();

app.UseSession();

app.UseAuthorization();

app.MapStaticAssets();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}")
    .WithStaticAssets();

app.Run();
