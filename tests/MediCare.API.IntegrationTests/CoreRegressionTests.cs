using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using MediCare.Data;
using MediCare.Services.Dtos;
using MediCare.Services.Entities;
using MediCare.Services.Enums;
using MediCare.Services.Security;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace MediCare.API.IntegrationTests;

public class CoreRegressionTests : IClassFixture<MediCareApiFactory>
{
    private readonly MediCareApiFactory _factory;

    public CoreRegressionTests(MediCareApiFactory factory)
    {
        _factory = factory;
    }

    [Fact]
    public async Task Specializations_ArePublicAndOrderedByName()
    {
        using HttpClient client = _factory.CreateClient();
        using IServiceScope scope = _factory.Services.CreateScope();
        AppDbContext db = scope.ServiceProvider.GetRequiredService<AppDbContext>();

        string suffix = Guid.NewGuid().ToString("N");
        string firstName = "AAA Regression " + suffix;
        string secondName = "ZZZ Regression " + suffix;

        db.Specializations.AddRange(
            new Specialization { Name = secondName },
            new Specialization { Name = firstName });
        await db.SaveChangesAsync();

        using HttpResponseMessage response = await client.GetAsync("/api/v1/specializations");
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        List<SpecializationOptionDto>? items =
            await response.Content.ReadFromJsonAsync<List<SpecializationOptionDto>>();

        Assert.NotNull(items);
        Assert.NotEmpty(items!);
        Assert.All(items!, item =>
        {
            Assert.True(item.SpecializationId > 0);
            Assert.False(string.IsNullOrWhiteSpace(item.Name));
        });

        string[] actualNames = items!.Select(item => item.Name).ToArray();
        string[] expectedNames = actualNames
            .OrderBy(name => name, StringComparer.OrdinalIgnoreCase)
            .ToArray();

        Assert.Equal(expectedNames, actualNames);
        Assert.Contains(firstName, actualNames);
        Assert.Contains(secondName, actualNames);
    }

    [Fact]
    public async Task DoctorRegistration_AcceptsARealSpecialization_AndRejectsAnUnknownOne()
    {
        using HttpClient client = _factory.CreateClient();
        using IServiceScope scope = _factory.Services.CreateScope();
        AppDbContext db = scope.ServiceProvider.GetRequiredService<AppDbContext>();

        int specializationId = await db.Specializations
            .OrderBy(item => item.SpecializationId)
            .Select(item => item.SpecializationId)
            .FirstAsync();

        string validEmail = "doctor.valid." + Guid.NewGuid().ToString("N") + "@integration.test";
        string validLicense = "VALID-" + Guid.NewGuid().ToString("N");

        using HttpResponseMessage valid = await IntegrationTestHelpers.RegisterDoctorAsync(
            client, specializationId, validEmail, validLicense);

        Assert.True(valid.StatusCode == HttpStatusCode.Created, await valid.Content.ReadAsStringAsync());

        string invalidEmail = "doctor.invalid." + Guid.NewGuid().ToString("N") + "@integration.test";
        using HttpResponseMessage invalid = await IntegrationTestHelpers.RegisterDoctorAsync(
            client, 999999, invalidEmail, "INVALID-" + Guid.NewGuid().ToString("N"));

        Assert.Equal(HttpStatusCode.BadRequest, invalid.StatusCode);

        ProblemDetails? problem = await invalid.Content.ReadFromJsonAsync<ProblemDetails>();
        Assert.NotNull(problem);
        Assert.Contains("specialization does not exist", problem!.Detail ?? string.Empty);
    }

    [Fact]
    public async Task Registration_RejectsTheReservedDemoEmailDomain()
    {
        using HttpClient client = _factory.CreateClient();
        using IServiceScope scope = _factory.Services.CreateScope();
        AppDbContext db = scope.ServiceProvider.GetRequiredService<AppDbContext>();

        int specializationId = await db.Specializations
            .OrderBy(item => item.SpecializationId)
            .Select(item => item.SpecializationId)
            .FirstAsync();

        string patientEmail = "reserved.patient." + Guid.NewGuid().ToString("N") + "@MediCare.Test";
        using HttpResponseMessage patient = await client.PostAsJsonAsync(
            "/api/v1/auth/register/patient",
            new
            {
                fullName = "Reserved Patient",
                email = patientEmail,
                phoneNumber = "01020000009",
                password = IntegrationTestHelpers.DoctorPassword,
                dateOfBirth = "1990-01-01",
                gender = Gender.Female
            });

        Assert.Equal(HttpStatusCode.BadRequest, patient.StatusCode);
        ProblemDetails? patientProblem = await patient.Content.ReadFromJsonAsync<ProblemDetails>();
        Assert.Contains("@medicare.test", patientProblem?.Detail ?? string.Empty);

        string doctorEmail = "reserved.doctor." + Guid.NewGuid().ToString("N") + "@MediCare.Test";
        using HttpResponseMessage doctor = await IntegrationTestHelpers.RegisterDoctorAsync(
            client,
            specializationId,
            doctorEmail,
            "RESERVED-" + Guid.NewGuid().ToString("N"));

        Assert.Equal(HttpStatusCode.BadRequest, doctor.StatusCode);
        ProblemDetails? doctorProblem = await doctor.Content.ReadFromJsonAsync<ProblemDetails>();
        Assert.Contains("@medicare.test", doctorProblem?.Detail ?? string.Empty);

        Assert.False(await db.Users.AnyAsync(user => user.Email == patientEmail || user.Email == doctorEmail));
    }

    [Fact]
    public async Task Admin_CannotCreateADuplicateSpecialization_IgnoringCaseAndWhitespace()
    {
        using HttpClient client = _factory.CreateClient();
        using IServiceScope scope = _factory.Services.CreateScope();
        AppDbContext db = scope.ServiceProvider.GetRequiredService<AppDbContext>();

        string existingName = await db.Specializations
            .OrderBy(item => item.SpecializationId)
            .Select(item => item.Name)
            .FirstAsync();
        int before = await db.Specializations.CountAsync();

        string token = await IntegrationTestHelpers.LoginAsync(
            client, MediCareApiFactory.AdminEmail, MediCareApiFactory.AdminPassword);
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);

        using HttpResponseMessage response = await client.PostAsJsonAsync(
            "/api/v1/admin/specializations",
            new { name = "  " + existingName.ToUpperInvariant() + "  " });

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);

        using IServiceScope verifyScope = _factory.Services.CreateScope();
        AppDbContext verifyDb = verifyScope.ServiceProvider.GetRequiredService<AppDbContext>();
        Assert.Equal(before, await verifyDb.Specializations.CountAsync());
    }

    [Fact]
    public async Task InactiveApprovedDoctor_IsHiddenFromPublicEndpoints()
    {
        using HttpClient client = _factory.CreateClient();
        using IServiceScope scope = _factory.Services.CreateScope();
        AppDbContext db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        UserManager<ApplicationUser> userManager =
            scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();

        int specializationId = await db.Specializations
            .OrderBy(item => item.SpecializationId)
            .Select(item => item.SpecializationId)
            .FirstAsync();

        ApplicationUser active = await IntegrationTestHelpers.CreateDoctorUserAsync(
            userManager, specializationId, DoctorApprovalStatus.Approved);
        ApplicationUser inactive = await IntegrationTestHelpers.CreateDoctorUserAsync(
            userManager, specializationId, DoctorApprovalStatus.Approved);

        inactive.IsActive = false;
        IdentityResult update = await userManager.UpdateAsync(inactive);
        Assert.True(update.Succeeded, string.Join("; ", update.Errors.Select(error => error.Description)));

        int activeDoctorId = active.Doctor!.DoctorId;
        int inactiveDoctorId = inactive.Doctor!.DoctorId;

        using HttpResponseMessage listResponse = await client.GetAsync("/api/v1/doctors");
        Assert.Equal(HttpStatusCode.OK, listResponse.StatusCode);

        List<DoctorDto>? doctors = await listResponse.Content.ReadFromJsonAsync<List<DoctorDto>>();
        Assert.NotNull(doctors);
        Assert.Contains(doctors!, doctor => doctor.DoctorId == activeDoctorId);
        Assert.DoesNotContain(doctors!, doctor => doctor.DoctorId == inactiveDoctorId);

        using HttpResponseMessage activeResponse = await client.GetAsync($"/api/v1/doctors/{activeDoctorId}");
        Assert.Equal(HttpStatusCode.OK, activeResponse.StatusCode);

        using HttpResponseMessage inactiveResponse = await client.GetAsync($"/api/v1/doctors/{inactiveDoctorId}");
        Assert.Equal(HttpStatusCode.NotFound, inactiveResponse.StatusCode);
    }

    [Fact]
    public async Task HealthEndpoints_ReturnOnlyHealthyText()
    {
        using HttpClient client = _factory.CreateClient();

        using HttpResponseMessage liveness = await client.GetAsync("/health");
        Assert.Equal(HttpStatusCode.OK, liveness.StatusCode);
        Assert.Equal("healthy", await liveness.Content.ReadAsStringAsync());

        using HttpResponseMessage readiness = await client.GetAsync("/health/ready");
        Assert.Equal(HttpStatusCode.OK, readiness.StatusCode);
        Assert.Equal("healthy", await readiness.Content.ReadAsStringAsync());
    }

    [Fact]
    public async Task Login_LocksTheAccountAfterFiveFailedAttempts()
    {
        using HttpClient client = _factory.CreateClient();
        using IServiceScope scope = _factory.Services.CreateScope();
        UserManager<ApplicationUser> userManager =
            scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();

        ApplicationUser patient = await IntegrationTestHelpers.CreatePatientUserAsync(userManager);

        for (int attempt = 1; attempt <= 5; attempt++)
        {
            using HttpResponseMessage response = await client.PostAsJsonAsync(
                "/api/v1/auth/login",
                new { email = patient.Email, password = "Wrong@12345" });

            HttpStatusCode expected = attempt < 5
                ? HttpStatusCode.Unauthorized
                : HttpStatusCode.Locked;

            Assert.Equal(expected, response.StatusCode);
        }

        using HttpResponseMessage correctPassword = await client.PostAsJsonAsync(
            "/api/v1/auth/login",
            new { email = patient.Email, password = IntegrationTestHelpers.DoctorPassword });

        Assert.Equal(HttpStatusCode.Locked, correctPassword.StatusCode);
    }

    [Fact]
    public async Task ForgotPassword_ReturnsAccepted_ForKnownAndUnknownEmails()
    {
        using HttpClient client = _factory.CreateClient();

        using HttpResponseMessage known = await client.PostAsJsonAsync(
            "/api/v1/auth/forgotpassword",
            new { email = MediCareApiFactory.AdminEmail });
        Assert.Equal(HttpStatusCode.Accepted, known.StatusCode);

        using HttpResponseMessage unknown = await client.PostAsJsonAsync(
            "/api/v1/auth/forgotpassword",
            new { email = "missing." + Guid.NewGuid().ToString("N") + "@integration.test" });
        Assert.Equal(HttpStatusCode.Accepted, unknown.StatusCode);
    }
}
