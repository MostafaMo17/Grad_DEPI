using System.Net;
using System.Net.Http.Headers;
using MediCare.Data;
using MediCare.Services.Entities;
using MediCare.Services.Enums;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace MediCare.API.IntegrationTests;

public class ClinicalAuthorizationTests : IClassFixture<MediCareApiFactory>
{
    private readonly MediCareApiFactory _factory;

    public ClinicalAuthorizationTests(MediCareApiFactory factory)
    {
        _factory = factory;
    }

    [Fact]
    public async Task PendingDoctorIsForbidden_ButApprovedDoctorCanUseClinicalEndpoints()
    {
        using HttpClient client = _factory.CreateClient();
        using IServiceScope scope = _factory.Services.CreateScope();
        AppDbContext db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        UserManager<ApplicationUser> userManager =
            scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();

        int specializationId = await db.Specializations
            .OrderBy(s => s.SpecializationId)
            .Select(s => s.SpecializationId)
            .FirstAsync();

        ApplicationUser pendingDoctor = await IntegrationTestHelpers.CreateDoctorUserAsync(
            userManager, specializationId, DoctorApprovalStatus.Pending);
        ApplicationUser approvedDoctor = await IntegrationTestHelpers.CreateDoctorUserAsync(
            userManager, specializationId, DoctorApprovalStatus.Approved);

        string pendingToken = await IntegrationTestHelpers.LoginAsync(client, pendingDoctor.Email!);
        string approvedToken = await IntegrationTestHelpers.LoginAsync(client, approvedDoctor.Email!);

        client.DefaultRequestHeaders.Authorization =
            new AuthenticationHeaderValue("Bearer", pendingToken);

        using HttpResponseMessage pendingRecords =
            await client.GetAsync("/api/v1/medical-records/my-records");
        Assert.Equal(HttpStatusCode.Forbidden, pendingRecords.StatusCode);

        using HttpResponseMessage pendingPatient =
            await client.GetAsync("/api/v1/patients/999999");
        Assert.Equal(HttpStatusCode.Forbidden, pendingPatient.StatusCode);

        client.DefaultRequestHeaders.Authorization =
            new AuthenticationHeaderValue("Bearer", approvedToken);

        using HttpResponseMessage approvedRecords =
            await client.GetAsync("/api/v1/medical-records/my-records");
        Assert.Equal(HttpStatusCode.OK, approvedRecords.StatusCode);

        using HttpResponseMessage approvedPatient =
            await client.GetAsync("/api/v1/patients/999999");
        Assert.Equal(HttpStatusCode.NotFound, approvedPatient.StatusCode);
    }
}
