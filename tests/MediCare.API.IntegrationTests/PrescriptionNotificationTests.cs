using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using MediCare.Data;
using MediCare.Services.Dtos;
using MediCare.Services.Entities;
using MediCare.Services.Enums;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace MediCare.API.IntegrationTests;

public class PrescriptionIssuedNotificationTests : IClassFixture<MediCareApiFactory>
{
    private readonly MediCareApiFactory _factory;

    public PrescriptionIssuedNotificationTests(MediCareApiFactory factory)
    {
        _factory = factory;
    }

    [Fact]
    public async Task CreatingAPrescription_NotifiesThePatient_WithAPrescriptionLink()
    {
        using HttpClient client = _factory.CreateClient();
        using IServiceScope setupScope = _factory.Services.CreateScope();
        AppDbContext setupDb = setupScope.ServiceProvider.GetRequiredService<AppDbContext>();
        UserManager<ApplicationUser> userManager =
            setupScope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();

        int specializationId = await setupDb.Specializations
            .OrderBy(item => item.SpecializationId)
            .Select(item => item.SpecializationId)
            .FirstAsync();

        ApplicationUser doctor = await IntegrationTestHelpers.CreateDoctorUserAsync(
            userManager, specializationId, DoctorApprovalStatus.Approved);
        ApplicationUser patient = await IntegrationTestHelpers.CreatePatientUserAsync(userManager);

        DateTime startUtc = DateTime.UtcNow.AddDays(2);
        Appointment appointment = new()
        {
            DoctorId = doctor.Doctor!.DoctorId,
            PatientId = patient.Patient!.PatientId,
            AppointmentDate = DateOnly.FromDateTime(startUtc),
            StartDateTimeUtc = startUtc,
            EndDateTimeUtc = startUtc.AddMinutes(30),
            Status = AppointmentStatus.Confirmed,
            CreatedAtUtc = DateTime.UtcNow
        };
        setupDb.Appointments.Add(appointment);
        await setupDb.SaveChangesAsync();

        MedicalRecord record = new()
        {
            AppointmentId = appointment.AppointmentId,
            Symptoms = "Test symptoms",
            Diagnosis = "Test diagnosis",
            TreatmentNotes = "Test treatment"
        };
        setupDb.MedicalRecords.Add(record);
        await setupDb.SaveChangesAsync();

        string token = await IntegrationTestHelpers.LoginAsync(
            client, doctor.Email!, IntegrationTestHelpers.DoctorPassword);
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);

        const string medicationName = "RegressionOnlyMedication";
        using HttpResponseMessage response = await client.PostAsJsonAsync(
            "/api/v1/prescriptions",
            new
            {
                medicalRecordId = record.MedicalRecordId,
                notes = "Test notes",
                items = new[]
                {
                    new
                    {
                        medicationName,
                        dose = "1 tablet",
                        frequency = "Once daily",
                        duration = "5 days",
                        instructions = "After food"
                    }
                }
            });

        Assert.True(response.StatusCode == HttpStatusCode.Created, await response.Content.ReadAsStringAsync());
        PrescriptionDto? created = await response.Content.ReadFromJsonAsync<PrescriptionDto>();
        Assert.NotNull(created);

        using IServiceScope verifyScope = _factory.Services.CreateScope();
        AppDbContext verifyDb = verifyScope.ServiceProvider.GetRequiredService<AppDbContext>();

        Notification notification = await verifyDb.Notifications
            .SingleAsync(item =>
                item.UserId == patient.Id
                && item.Type == NotificationType.PrescriptionIssued);

        Assert.Equal("Prescription issued", notification.Title);
        Assert.Equal(
            "/Prescriptions/Details/" + created!.PrescriptionId,
            notification.Link);
        Assert.DoesNotContain(medicationName, notification.Message);
    }
}

public class PrescriptionNotificationFailureTests : IClassFixture<ThrowingNotificationApiFactory>
{
    private readonly ThrowingNotificationApiFactory _factory;

    public PrescriptionNotificationFailureTests(ThrowingNotificationApiFactory factory)
    {
        _factory = factory;
    }

    [Fact]
    public async Task PrescriptionCreation_StillSucceeds_WhenNotificationCreationFails()
    {
        using HttpClient client = _factory.CreateClient();
        using IServiceScope setupScope = _factory.Services.CreateScope();
        AppDbContext setupDb = setupScope.ServiceProvider.GetRequiredService<AppDbContext>();
        UserManager<ApplicationUser> userManager =
            setupScope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();

        int specializationId = await setupDb.Specializations
            .OrderBy(item => item.SpecializationId)
            .Select(item => item.SpecializationId)
            .FirstAsync();

        ApplicationUser doctor = await IntegrationTestHelpers.CreateDoctorUserAsync(
            userManager, specializationId, DoctorApprovalStatus.Approved);
        ApplicationUser patient = await IntegrationTestHelpers.CreatePatientUserAsync(userManager);

        DateTime startUtc = DateTime.UtcNow.AddDays(2);
        Appointment appointment = new()
        {
            DoctorId = doctor.Doctor!.DoctorId,
            PatientId = patient.Patient!.PatientId,
            AppointmentDate = DateOnly.FromDateTime(startUtc),
            StartDateTimeUtc = startUtc,
            EndDateTimeUtc = startUtc.AddMinutes(30),
            Status = AppointmentStatus.Confirmed,
            CreatedAtUtc = DateTime.UtcNow
        };
        setupDb.Appointments.Add(appointment);
        await setupDb.SaveChangesAsync();

        MedicalRecord record = new()
        {
            AppointmentId = appointment.AppointmentId,
            Symptoms = "Test symptoms",
            Diagnosis = "Test diagnosis",
            TreatmentNotes = "Test treatment"
        };
        setupDb.MedicalRecords.Add(record);
        await setupDb.SaveChangesAsync();

        string token = await IntegrationTestHelpers.LoginAsync(
            client, doctor.Email!, IntegrationTestHelpers.DoctorPassword);
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);

        using HttpResponseMessage response = await client.PostAsJsonAsync(
            "/api/v1/prescriptions",
            new
            {
                medicalRecordId = record.MedicalRecordId,
                items = new[]
                {
                    new
                    {
                        medicationName = "FailureTestMedication",
                        dose = "1 tablet",
                        frequency = "Once daily",
                        duration = "5 days"
                    }
                }
            });

        Assert.True(response.StatusCode == HttpStatusCode.Created, await response.Content.ReadAsStringAsync());

        using IServiceScope verifyScope = _factory.Services.CreateScope();
        AppDbContext verifyDb = verifyScope.ServiceProvider.GetRequiredService<AppDbContext>();

        Assert.True(await verifyDb.Prescriptions.AnyAsync(item =>
            item.MedicalRecordId == record.MedicalRecordId));
        Assert.False(await verifyDb.Notifications.AnyAsync(item =>
            item.UserId == patient.Id
            && item.Type == NotificationType.PrescriptionIssued));
    }
}
