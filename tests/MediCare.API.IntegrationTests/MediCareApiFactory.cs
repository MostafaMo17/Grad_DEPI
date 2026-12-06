using MediCare.Data;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;

namespace MediCare.API.IntegrationTests;

// Creates a throw-away SQL Server database, applies the real migrations, and
// then starts the real API host. Tests are sequential (see AssemblyInfo.cs).
public class MediCareApiFactory : WebApplicationFactory<Program>
{
    private const string SigningKey =
        "integration-test-signing-key-0123456789-abcdefghijklmnopqrstuvwxyz";

    public const string AdminEmail = "admin@integration.test";
    public const string AdminPassword = "Admin@12345!";

    private readonly string _databaseName =
        "MediCare_Integration_" + Guid.NewGuid().ToString("N");

    public MediCareApiFactory()
    {
        DbContextOptions<AppDbContext> options = new DbContextOptionsBuilder<AppDbContext>()
            .UseSqlServer(ConnectionString)
            .Options;

        using AppDbContext db = new AppDbContext(options);
        db.Database.Migrate();
    }

    public string ConnectionString =>
        $"Server=.\\SQLEXPRESS;Database={_databaseName};Trusted_Connection=True;TrustServerCertificate=True;";

    protected virtual void ConfigureTestServices(IServiceCollection services)
    {
    }

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.ConfigureTestServices(ConfigureTestServices);
    }

    protected override IHost CreateHost(IHostBuilder builder)
    {
        Dictionary<string, string?> settings = new()
        {
            ["ASPNETCORE_ENVIRONMENT"] = "Testing",
            ["ConnectionStrings:DefaultConnection"] = ConnectionString,
            ["Jwt:SigningKey"] = SigningKey,
            ["Jwt:AccessTokenLifetimeDays"] = "1",
            ["Seed:ApplyMigrations"] = "false",
            ["Seed:Admin:Email"] = AdminEmail,
            ["Seed:Admin:FullName"] = "Integration Admin",
            ["Seed:Admin:Password"] = AdminPassword,
            ["Web:BaseUrl"] = "https://localhost"
        };

        Dictionary<string, string?> previous = new();

        foreach ((string key, string? value) in settings)
        {
            string environmentName = key.Replace(":", "__");
            previous[environmentName] = Environment.GetEnvironmentVariable(environmentName);
            Environment.SetEnvironmentVariable(environmentName, value);
        }

        try
        {
            return base.CreateHost(builder);
        }
        finally
        {
            foreach ((string name, string? value) in previous)
            {
                Environment.SetEnvironmentVariable(name, value);
            }
        }
    }

    protected override void Dispose(bool disposing)
    {
        base.Dispose(disposing);

        if (disposing)
        {
            DropDatabase();
        }
    }

    public override async ValueTask DisposeAsync()
    {
        await base.DisposeAsync();
        DropDatabase();
    }

    private void DropDatabase()
    {
        string masterConnectionString = new SqlConnectionStringBuilder(ConnectionString)
        {
            InitialCatalog = "master"
        }.ConnectionString;

        try
        {
            using SqlConnection connection = new SqlConnection(masterConnectionString);
            connection.Open();

            using SqlCommand command = connection.CreateCommand();
            command.CommandText =
                $"IF DB_ID(N'{_databaseName}') IS NOT NULL " +
                $"BEGIN ALTER DATABASE [{_databaseName}] SET SINGLE_USER WITH ROLLBACK IMMEDIATE; " +
                $"DROP DATABASE [{_databaseName}]; END";
            command.ExecuteNonQuery();
        }
        catch (SqlException)
        {
            // Tests must not fail because cleanup could not drop the throw-away database.
        }
    }
}
