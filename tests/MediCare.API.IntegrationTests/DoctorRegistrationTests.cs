using System.Net;
using System.Net.Http.Json;
using MediCare.Data;
using MediCare.Services.Entities;
using MediCare.Services.Enums;
using MediCare.Services.Security;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace MediCare.API.IntegrationTests;

public class DoctorRegistrationTests : IClassFixture<MediCareApiFactory>
{
    private readonly MediCareApiFactory _factory;

    public DoctorRegistrationTests(MediCareApiFactory factory)
    {
        _factory = factory;
    }

    [Fact]
    public async Task RegisterDoctor_NotifiesEveryActiveAdmin_WithApplicationDetails()
    {
        using HttpClient client = _factory.CreateClient();
        using IServiceScope setupScope = _factory.Services.CreateScope();
        AppDbContext setupDb = setupScope.ServiceProvider.GetRequiredService<AppDbContext>();
        UserManager<ApplicationUser> userManager =
            setupScope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();

        // Tests in this class share one database; start from a clean notification table.
        setupDb.Notifications.RemoveRange(setupDb.Notifications);
        await setupDb.SaveChangesAsync();

        var specialization = await setupDb.Specializations
            .OrderBy(s => s.SpecializationId)
            .Select(s => new { s.SpecializationId, s.Name })
            .FirstAsync();

        ApplicationUser extraActiveAdmin =
            await IntegrationTestHelpers.CreateAdminUserAsync(userManager, isActive: true);
        ApplicationUser inactiveAdmin =
            await IntegrationTestHelpers.CreateAdminUserAsync(userManager, isActive: false);

        IList<ApplicationUser> admins = await userManager.GetUsersInRoleAsync(RoleNames.Admin);
        HashSet<int> activeAdminIds = admins
            .Where(admin => admin.IsActive)
            .Select(admin => admin.Id)
            .ToHashSet();

        Assert.Contains(extraActiveAdmin.Id, activeAdminIds);
        Assert.DoesNotContain(inactiveAdmin.Id, activeAdminIds);

        string email = "doctor." + Guid.NewGuid().ToString("N") + "@integration.test";
        string license = "LIC-" + Guid.NewGuid().ToString("N");

        using HttpResponseMessage response = await IntegrationTestHelpers.RegisterDoctorAsync(
            client,
            specialization.SpecializationId,
            email,
            license,
            fullName: "Nora Test",
            yearsOfExperience: 9);

        string responseBody = await response.Content.ReadAsStringAsync();
        Assert.True(response.StatusCode == HttpStatusCode.Created, responseBody);

        using IServiceScope verifyScope = _factory.Services.CreateScope();
        AppDbContext verifyDb = verifyScope.ServiceProvider.GetRequiredService<AppDbContext>();

        List<Notification> notifications = await verifyDb.Notifications
            .Where(notification => notification.Type == NotificationType.DoctorApplication)
            .ToListAsync();

        Assert.Equal(activeAdminIds.Count, notifications.Count);

        foreach (int adminId in activeAdminIds)
        {
            Notification notification = Assert.Single(
                notifications, item => item.UserId == adminId);

            Assert.Equal("New Doctor Application", notification.Title);
            Assert.Contains("Dr. Nora Test", notification.Message);
            Assert.Contains(specialization.Name, notification.Message);
            Assert.Contains(email, notification.Message);
            Assert.Contains("01020000000", notification.Message);
            Assert.Contains(license, notification.Message);
            Assert.Contains("9 years", notification.Message);
            Assert.Contains("Status: Pending Review", notification.Message);
            Assert.StartsWith("/Admin/Doctors?status=Pending&search=", notification.Link);
        }

        Assert.DoesNotContain(notifications, item => item.UserId == inactiveAdmin.Id);

        Doctor doctor = await verifyDb.Doctors
            .Include(item => item.User)
            .SingleAsync(item => item.LicenseNumber == license);

        Assert.Equal(DoctorApprovalStatus.Pending, doctor.ApprovalStatus);
        Assert.Equal(9, doctor.YearsOfExperience);
        Assert.Equal(email, doctor.User.Email);
    }

    [Fact]
    public async Task RegisterDoctor_WithDuplicateLicense_ReturnsConflict_AndSavesOneDoctor()
    {
        using HttpClient client = _factory.CreateClient();
        using IServiceScope setupScope = _factory.Services.CreateScope();
        AppDbContext setupDb = setupScope.ServiceProvider.GetRequiredService<AppDbContext>();

        int specializationId = await setupDb.Specializations
            .OrderBy(s => s.SpecializationId)
            .Select(s => s.SpecializationId)
            .FirstAsync();

        string license = "DUP-" + Guid.NewGuid().ToString("N");
        string firstEmail = "doctor.first." + Guid.NewGuid().ToString("N") + "@integration.test";
        string secondEmail = "doctor.second." + Guid.NewGuid().ToString("N") + "@integration.test";

        using HttpResponseMessage first = await IntegrationTestHelpers.RegisterDoctorAsync(
            client, specializationId, firstEmail, license);
        Assert.True(first.StatusCode == HttpStatusCode.Created, await first.Content.ReadAsStringAsync());

        using HttpResponseMessage second = await IntegrationTestHelpers.RegisterDoctorAsync(
            client, specializationId, secondEmail, license);

        Assert.Equal(HttpStatusCode.Conflict, second.StatusCode);

        ProblemDetails? problem = await second.Content.ReadFromJsonAsync<ProblemDetails>();
        Assert.NotNull(problem);
        Assert.Contains("license number already exists", problem!.Detail ?? string.Empty);

        using IServiceScope verifyScope = _factory.Services.CreateScope();
        AppDbContext verifyDb = verifyScope.ServiceProvider.GetRequiredService<AppDbContext>();
        int savedDoctors = await verifyDb.Doctors.CountAsync(item => item.LicenseNumber == license);
        Assert.Equal(1, savedDoctors);
    }
}
