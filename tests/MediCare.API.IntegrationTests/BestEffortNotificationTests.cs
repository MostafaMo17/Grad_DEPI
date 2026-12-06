using System.Net;
using MediCare.Data;
using MediCare.Services.Dtos;
using MediCare.Services.Entities;
using MediCare.Services.Enums;
using MediCare.Services.Interfaces;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace MediCare.API.IntegrationTests;

public sealed class ThrowingNotificationApiFactory : MediCareApiFactory
{
    protected override void ConfigureTestServices(IServiceCollection services)
    {
        services.RemoveAll<INotificationService>();
        services.AddScoped<INotificationService, ThrowingNotificationService>();
    }

    private sealed class ThrowingNotificationService : INotificationService
    {
        public Task CreateAsync(
            int userId,
            NotificationType type,
            string title,
            string message,
            string? link = null)
        {
            throw new InvalidOperationException("Simulated notification outage.");
        }

        public Task<PagedResultDto<NotificationDto>> GetMyNotificationsAsync(
            int userId, bool unreadOnly, int page, int pageSize)
        {
            throw new NotSupportedException();
        }

        public Task<int> GetUnreadCountAsync(int userId)
        {
            throw new NotSupportedException();
        }

        public Task<NotificationDto> MarkAsReadAsync(int userId, int notificationId)
        {
            throw new NotSupportedException();
        }

        public Task MarkAllAsReadAsync(int userId)
        {
            throw new NotSupportedException();
        }
    }
}

public class BestEffortNotificationTests : IClassFixture<ThrowingNotificationApiFactory>
{
    private readonly ThrowingNotificationApiFactory _factory;

    public BestEffortNotificationTests(ThrowingNotificationApiFactory factory)
    {
        _factory = factory;
    }

    [Fact]
    public async Task DoctorRegistrationStillSucceeds_WhenNotificationCreationFails()
    {
        using HttpClient client = _factory.CreateClient();
        using IServiceScope setupScope = _factory.Services.CreateScope();
        AppDbContext setupDb = setupScope.ServiceProvider.GetRequiredService<AppDbContext>();

        int specializationId = await setupDb.Specializations
            .OrderBy(s => s.SpecializationId)
            .Select(s => s.SpecializationId)
            .FirstAsync();

        string email = "doctor." + Guid.NewGuid().ToString("N") + "@integration.test";
        string license = "BEST-" + Guid.NewGuid().ToString("N");

        using HttpResponseMessage response = await IntegrationTestHelpers.RegisterDoctorAsync(
            client, specializationId, email, license, fullName: "Best Effort Test");

        Assert.True(
            response.StatusCode == HttpStatusCode.Created,
            await response.Content.ReadAsStringAsync());

        using IServiceScope verifyScope = _factory.Services.CreateScope();
        AppDbContext verifyDb = verifyScope.ServiceProvider.GetRequiredService<AppDbContext>();

        Doctor? doctor = await verifyDb.Doctors
            .Include(item => item.User)
            .SingleOrDefaultAsync(item => item.LicenseNumber == license);

        Assert.NotNull(doctor);
        Assert.Equal(DoctorApprovalStatus.Pending, doctor!.ApprovalStatus);
        Assert.Equal(email, doctor.User.Email);
        Assert.False(await verifyDb.Notifications.AnyAsync());
    }
}
