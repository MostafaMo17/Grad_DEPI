using MediCare.Data;
using MediCare.Data.Seeding;
using MediCare.Services.Entities;
using MediCare.Services.Enums;
using MediCare.Services.Security;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace MediCare.API.IntegrationTests;

public class SeedingTests
{
    private const string DemoPassword = "MediCare@Demo123";
    private const string RealPassword = "Real@12345";

    [Fact]
    public async Task Seeders_AreIdempotent_WhenRunTwice()
    {
        using var factory = new MediCareApiFactory();
        using IServiceScope scope = factory.Services.CreateScope();
        IServiceProvider services = scope.ServiceProvider;

        AppDbContext db = services.GetRequiredService<AppDbContext>();
        IdentitySeeder identitySeeder = services.GetRequiredService<IdentitySeeder>();
        SpecializationSeeder specializationSeeder = services.GetRequiredService<SpecializationSeeder>();

        // Remove one default row, then prove the seeder restores only that missing
        // specialization without changing the IDs of the existing rows.
        List<Specialization> original = await db.Specializations
            .AsNoTracking()
            .OrderBy(s => s.SpecializationId)
            .ToListAsync();
        Assert.Equal(8, original.Count);

        Specialization removed = original[0];
        db.Specializations.Remove(removed);
        await db.SaveChangesAsync();

        await identitySeeder.SeedAsync();
        await specializationSeeder.SeedAsync();

        foreach (Specialization specialization in original.Skip(1))
        {
            int currentId = await db.Specializations
                .AsNoTracking()
                .Where(s => s.Name == specialization.Name)
                .Select(s => s.SpecializationId)
                .SingleAsync();

            Assert.Equal(specialization.SpecializationId, currentId);
        }

        Assert.Equal(8, await db.Specializations.CountAsync());
        Assert.NotNull(await db.Specializations
            .AsNoTracking()
            .SingleOrDefaultAsync(s => s.Name == removed.Name));

        DemoDataSeeder demoSeeder = CreateDemoSeeder(services, db, enabled: true);
        await demoSeeder.SeedAsync();

        SeederSnapshot firstRun = await SnapshotAsync(db);

        await demoSeeder.SeedAsync();
        await identitySeeder.SeedAsync();
        await specializationSeeder.SeedAsync();

        SeederSnapshot secondRun = await SnapshotAsync(db);

        Assert.Equal(firstRun, secondRun);
    }

    [Fact]
    public async Task DemoSeeder_DoesNotRun_WhenDisabled()
    {
        using var factory = new MediCareApiFactory();
        using IServiceScope scope = factory.Services.CreateScope();
        IServiceProvider services = scope.ServiceProvider;

        AppDbContext db = services.GetRequiredService<AppDbContext>();

        DemoDataSeeder demoSeeder = CreateDemoSeeder(services, db, enabled: false);
        await demoSeeder.SeedAsync();

        Assert.Equal(0, await db.Users.CountAsync(user =>
            user.Email != null && user.Email.StartsWith("demo.")));
        Assert.Equal(0, await db.Doctors.CountAsync());
        Assert.Equal(0, await db.Patients.CountAsync());
        Assert.Equal(0, await db.Appointments.CountAsync());
        Assert.Equal(0, await db.MedicalRecords.CountAsync());
    }

    [Fact]
    public async Task DemoSeeder_DoesNotModify_RealAccounts()
    {
        using var factory = new MediCareApiFactory();
        using IServiceScope scope = factory.Services.CreateScope();
        IServiceProvider services = scope.ServiceProvider;

        AppDbContext db = services.GetRequiredService<AppDbContext>();
        UserManager<ApplicationUser> userManager =
            services.GetRequiredService<UserManager<ApplicationUser>>();

        string email = "real.patient." + Guid.NewGuid().ToString("N") + "@integration.test";
        ApplicationUser realUser = new()
        {
            FullName = "Real Patient",
            UserName = email,
            Email = email,
            PhoneNumber = "01020000003",
            IsActive = true,
            EmailConfirmed = true
        };

        IdentityResult create = await userManager.CreateAsync(realUser, RealPassword);
        Assert.True(create.Succeeded, Describe(create));

        IdentityResult addRole = await userManager.AddToRoleAsync(realUser, RoleNames.Patient);
        Assert.True(addRole.Succeeded, Describe(addRole));

        var realPatient = new Patient
        {
            UserId = realUser.Id,
            DateOfBirth = new DateOnly(1990, 5, 20),
            Gender = Gender.Female,
            MedicalHistory = "No chronic conditions",
            Allergies = "None known"
        };

        db.Patients.Add(realPatient);
        await db.SaveChangesAsync();

        ApplicationUser before = await db.Users
            .AsNoTracking()
            .SingleAsync(user => user.Id == realUser.Id);
        Patient beforePatient = await db.Patients
            .AsNoTracking()
            .SingleAsync(patient => patient.PatientId == realPatient.PatientId);
        string beforeRoles = string.Join(",", (await userManager.GetRolesAsync(realUser)).OrderBy(role => role));

        DemoDataSeeder demoSeeder = CreateDemoSeeder(services, db, enabled: true);
        await demoSeeder.SeedAsync();

        ApplicationUser after = await db.Users
            .AsNoTracking()
            .SingleAsync(user => user.Id == realUser.Id);
        Patient afterPatient = await db.Patients
            .AsNoTracking()
            .SingleAsync(patient => patient.PatientId == realPatient.PatientId);
        string afterRoles = string.Join(",", (await userManager.GetRolesAsync(realUser)).OrderBy(role => role));

        Assert.Equal(before.PasswordHash, after.PasswordHash);
        Assert.Equal(before.SecurityStamp, after.SecurityStamp);
        Assert.Equal(before.FullName, after.FullName);
        Assert.Equal(before.IsActive, after.IsActive);
        Assert.Equal(before.EmailConfirmed, after.EmailConfirmed);
        Assert.Equal(beforeRoles, afterRoles);
        Assert.True(await userManager.CheckPasswordAsync(realUser, RealPassword));

        Assert.Equal(beforePatient.DateOfBirth, afterPatient.DateOfBirth);
        Assert.Equal(beforePatient.Gender, afterPatient.Gender);
        Assert.Equal(beforePatient.MedicalHistory, afterPatient.MedicalHistory);
        Assert.Equal(beforePatient.Allergies, afterPatient.Allergies);
        Assert.Equal(0, await db.Appointments.CountAsync(a => a.PatientId == realPatient.PatientId));
    }

    private static DemoDataSeeder CreateDemoSeeder(
        IServiceProvider services,
        AppDbContext db,
        bool enabled)
    {
        IConfiguration configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["Seed:Demo:Enabled"] = enabled ? "true" : "false",
                ["Seed:Demo:Password"] = DemoPassword
            })
            .Build();

        return new DemoDataSeeder(
            db,
            services.GetRequiredService<UserManager<ApplicationUser>>(),
            services.GetRequiredService<RoleManager<IdentityRole<int>>>(),
            configuration,
            services.GetRequiredService<ILogger<DemoDataSeeder>>());
    }

    private static async Task<SeederSnapshot> SnapshotAsync(AppDbContext db)
    {
        return new SeederSnapshot(
            await db.Users.CountAsync(),
            await db.Roles.CountAsync(),
            await db.Specializations.CountAsync(),
            await db.Doctors.CountAsync(),
            await db.Patients.CountAsync(),
            await db.DoctorSchedules.CountAsync(),
            await db.DoctorVacations.CountAsync(),
            await db.Appointments.CountAsync(),
            await db.MedicalRecords.CountAsync(),
            await db.Prescriptions.CountAsync(),
            await db.PrescriptionItems.CountAsync());
    }

    private static string Describe(IdentityResult result)
    {
        return string.Join("; ", result.Errors.Select(error => error.Code + ": " + error.Description));
    }

    private sealed record SeederSnapshot(
        int Users,
        int Roles,
        int Specializations,
        int Doctors,
        int Patients,
        int Schedules,
        int Vacations,
        int Appointments,
        int MedicalRecords,
        int Prescriptions,
        int PrescriptionItems);
}
