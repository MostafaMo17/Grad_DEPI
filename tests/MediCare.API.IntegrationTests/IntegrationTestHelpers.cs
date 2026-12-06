using System.Net.Http.Json;
using MediCare.Services.Dtos;
using MediCare.Services.Entities;
using MediCare.Services.Enums;
using MediCare.Services.Security;
using Microsoft.AspNetCore.Identity;

namespace MediCare.API.IntegrationTests;

internal static class IntegrationTestHelpers
{
    public const string DoctorPassword = "Doctor@12345";

    public static Task<HttpResponseMessage> RegisterDoctorAsync(
        HttpClient client,
        int specializationId,
        string email,
        string licenseNumber,
        string fullName = "Test Doctor",
        int yearsOfExperience = 5)
    {
        return client.PostAsJsonAsync("/api/v1/auth/register/doctor", new
        {
            fullName,
            email,
            phoneNumber = "01020000000",
            password = DoctorPassword,
            specializationId,
            licenseNumber,
            consultationFee = 250.50m,
            yearsOfExperience
        });
    }

    public static async Task<ApplicationUser> CreateDoctorUserAsync(
        UserManager<ApplicationUser> userManager,
        int specializationId,
        DoctorApprovalStatus approvalStatus)
    {
        string email = "doctor." + Guid.NewGuid().ToString("N") + "@integration.test";
        ApplicationUser user = new ApplicationUser
        {
            FullName = "Dr. " + approvalStatus + " Test",
            UserName = email,
            Email = email,
            PhoneNumber = "01020000001",
            IsActive = true,
            EmailConfirmed = true,
            Doctor = new Doctor
            {
                SpecializationId = specializationId,
                LicenseNumber = "AUTH-" + Guid.NewGuid().ToString("N"),
                ConsultationFee = 100m,
                ApprovalStatus = approvalStatus
            }
        };

        IdentityResult create = await userManager.CreateAsync(user, DoctorPassword);
        Assert.True(create.Succeeded, Describe(create));

        IdentityResult role = await userManager.AddToRoleAsync(user, RoleNames.Doctor);
        Assert.True(role.Succeeded, Describe(role));

        return user;
    }

    public static async Task<ApplicationUser> CreatePatientUserAsync(
        UserManager<ApplicationUser> userManager)
    {
        string email = "patient." + Guid.NewGuid().ToString("N") + "@integration.test";
        ApplicationUser user = new ApplicationUser
        {
            FullName = "Test Patient",
            UserName = email,
            Email = email,
            PhoneNumber = "01020000003",
            IsActive = true,
            EmailConfirmed = true,
            Patient = new Patient
            {
                DateOfBirth = new DateOnly(1992, 4, 12),
                Gender = Gender.Female,
                MedicalHistory = "None",
                Allergies = "None known"
            }
        };

        IdentityResult create = await userManager.CreateAsync(user, DoctorPassword);
        Assert.True(create.Succeeded, Describe(create));

        IdentityResult role = await userManager.AddToRoleAsync(user, RoleNames.Patient);
        Assert.True(role.Succeeded, Describe(role));

        return user;
    }

    public static async Task<ApplicationUser> CreateAdminUserAsync(
        UserManager<ApplicationUser> userManager,
        bool isActive)
    {
        string email = "admin." + Guid.NewGuid().ToString("N") + "@integration.test";
        ApplicationUser user = new ApplicationUser
        {
            FullName = "Test Admin",
            UserName = email,
            Email = email,
            PhoneNumber = "01020000002",
            IsActive = isActive,
            EmailConfirmed = true
        };

        IdentityResult create = await userManager.CreateAsync(user, MediCareApiFactory.AdminPassword);
        Assert.True(create.Succeeded, Describe(create));

        IdentityResult role = await userManager.AddToRoleAsync(user, RoleNames.Admin);
        Assert.True(role.Succeeded, Describe(role));

        return user;
    }

    public static Task<string> LoginAsync(HttpClient client, string email)
    {
        return LoginAsync(client, email, DoctorPassword);
    }

    public static async Task<string> LoginAsync(HttpClient client, string email, string password)
    {
        using HttpResponseMessage response = await client.PostAsJsonAsync(
            "/api/v1/auth/login",
            new { email, password });

        string body = await response.Content.ReadAsStringAsync();
        Assert.True(response.IsSuccessStatusCode, body);

        LoginResponseDto? login = await response.Content.ReadFromJsonAsync<LoginResponseDto>();
        Assert.NotNull(login);
        Assert.False(string.IsNullOrWhiteSpace(login!.Token));
        return login.Token;
    }

    private static string Describe(IdentityResult result)
    {
        return string.Join("; ", result.Errors.Select(error => error.Code + ": " + error.Description));
    }
}
