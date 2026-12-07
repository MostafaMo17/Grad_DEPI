using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using MediCare.Data;
using MediCare.Services.Dtos;
using MediCare.Services.Entities;
using MediCare.Services.Enums;
using MediCare.Services.Time;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace MediCare.API.IntegrationTests;

public class AppointmentLifecycleTests : IClassFixture<MediCareApiFactory>
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web)
    {
        Converters = { new JsonStringEnumConverter() }
    };

    private readonly MediCareApiFactory _factory;

    public AppointmentLifecycleTests(MediCareApiFactory factory)
    {
        _factory = factory;
    }

    [Fact]
    public async Task Appointment_CanBeCreatedConfirmedAndCompleted()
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

        DateOnly date = CairoTime.Today().AddDays(1);
        setupDb.DoctorSchedules.Add(new DoctorSchedule
        {
            DoctorId = doctor.Doctor!.DoctorId,
            DayOfWeek = date.DayOfWeek,
            StartTime = new TimeOnly(8, 0),
            EndTime = new TimeOnly(18, 0),
            SlotLengthMinutes = 30,
            IsAvailable = true
        });
        await setupDb.SaveChangesAsync();

        string patientToken = await IntegrationTestHelpers.LoginAsync(
            client, patient.Email!, IntegrationTestHelpers.DoctorPassword);
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", patientToken);

        DateTime startUtc = CairoTime.ToUtc(date, new TimeOnly(10, 0));

        using HttpResponseMessage createResponse = await client.PostAsJsonAsync(
            "/api/v1/appointments",
            new
            {
                doctorId = doctor.Doctor!.DoctorId,
                startDateTimeUtc = startUtc,
                reason = "Lifecycle test"
            });

        Assert.True(
            createResponse.StatusCode == HttpStatusCode.Created,
            await createResponse.Content.ReadAsStringAsync());

        AppointmentDto? created =
            await createResponse.Content.ReadFromJsonAsync<AppointmentDto>(JsonOptions);
        Assert.NotNull(created);
        Assert.Equal(AppointmentStatus.Pending, created!.Status);

        string doctorToken = await IntegrationTestHelpers.LoginAsync(
            client, doctor.Email!, IntegrationTestHelpers.DoctorPassword);
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", doctorToken);

        using HttpResponseMessage confirmResponse =
            await client.PostAsync($"/api/v1/appointments/{created.AppointmentId}/confirm", null);
        Assert.True(
            confirmResponse.StatusCode == HttpStatusCode.OK,
            await confirmResponse.Content.ReadAsStringAsync());

        AppointmentDto? confirmed =
            await confirmResponse.Content.ReadFromJsonAsync<AppointmentDto>(JsonOptions);
        Assert.NotNull(confirmed);
        Assert.Equal(AppointmentStatus.Confirmed, confirmed!.Status);

        // Move the confirmed visit into the past so the complete action is allowed.
        using IServiceScope updateScope = _factory.Services.CreateScope();
        AppDbContext updateDb = updateScope.ServiceProvider.GetRequiredService<AppDbContext>();
        Appointment stored = await updateDb.Appointments
            .SingleAsync(item => item.AppointmentId == created.AppointmentId);
        stored.StartDateTimeUtc = DateTime.UtcNow.AddHours(-1);
        stored.EndDateTimeUtc = DateTime.UtcNow.AddMinutes(-30);
        stored.AppointmentDate = CairoTime.DateFromUtc(stored.StartDateTimeUtc);
        await updateDb.SaveChangesAsync();

        using HttpResponseMessage completeResponse =
            await client.PostAsync($"/api/v1/appointments/{created.AppointmentId}/complete", null);
        Assert.True(
            completeResponse.StatusCode == HttpStatusCode.OK,
            await completeResponse.Content.ReadAsStringAsync());

        AppointmentDto? completed =
            await completeResponse.Content.ReadFromJsonAsync<AppointmentDto>(JsonOptions);
        Assert.NotNull(completed);
        Assert.Equal(AppointmentStatus.Completed, completed!.Status);
    }

    [Fact]
    public async Task Patient_CannotCancelWithin24Hours_ButCanCancelOutsideIt()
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

        DateTime nowUtc = DateTime.UtcNow;
        Appointment farAway = new()
        {
            DoctorId = doctor.Doctor!.DoctorId,
            PatientId = patient.Patient!.PatientId,
            AppointmentDate = CairoTime.DateFromUtc(nowUtc.AddHours(48)),
            StartDateTimeUtc = nowUtc.AddHours(48),
            EndDateTimeUtc = nowUtc.AddHours(48).AddMinutes(30),
            Status = AppointmentStatus.Confirmed,
            CreatedAtUtc = nowUtc
        };
        Appointment tooSoon = new()
        {
            DoctorId = doctor.Doctor!.DoctorId,
            PatientId = patient.Patient!.PatientId,
            AppointmentDate = CairoTime.DateFromUtc(nowUtc.AddHours(3)),
            StartDateTimeUtc = nowUtc.AddHours(3),
            EndDateTimeUtc = nowUtc.AddHours(3).AddMinutes(30),
            Status = AppointmentStatus.Confirmed,
            CreatedAtUtc = nowUtc
        };
        setupDb.Appointments.AddRange(farAway, tooSoon);
        await setupDb.SaveChangesAsync();

        string token = await IntegrationTestHelpers.LoginAsync(
            client, patient.Email!, IntegrationTestHelpers.DoctorPassword);
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);

        using HttpResponseMessage tooSoonResponse =
            await client.PostAsync($"/api/v1/appointments/{tooSoon.AppointmentId}/cancel", null);
        Assert.Equal(HttpStatusCode.Conflict, tooSoonResponse.StatusCode);

        using HttpResponseMessage farAwayResponse =
            await client.PostAsync($"/api/v1/appointments/{farAway.AppointmentId}/cancel", null);
        Assert.True(
            farAwayResponse.StatusCode == HttpStatusCode.OK,
            await farAwayResponse.Content.ReadAsStringAsync());

        AppointmentDto? cancelled =
            await farAwayResponse.Content.ReadFromJsonAsync<AppointmentDto>(JsonOptions);
        Assert.NotNull(cancelled);
        Assert.Equal(AppointmentStatus.Cancelled, cancelled!.Status);

        using IServiceScope verifyScope = _factory.Services.CreateScope();
        AppDbContext verifyDb = verifyScope.ServiceProvider.GetRequiredService<AppDbContext>();
        Assert.Equal(
            AppointmentStatus.Confirmed,
            (await verifyDb.Appointments.SingleAsync(item => item.AppointmentId == tooSoon.AppointmentId)).Status);
        Assert.Equal(
            AppointmentStatus.Cancelled,
            (await verifyDb.Appointments.SingleAsync(item => item.AppointmentId == farAway.AppointmentId)).Status);
    }

    [Fact]
    public async Task DoctorAppointmentList_IncludesPatientAge_ButPatientListDoesNot()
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

        DateTime nowUtc = DateTime.UtcNow;
        Appointment appointment = new()
        {
            DoctorId = doctor.Doctor!.DoctorId,
            PatientId = patient.Patient!.PatientId,
            AppointmentDate = CairoTime.DateFromUtc(nowUtc.AddDays(2)),
            StartDateTimeUtc = nowUtc.AddDays(2),
            EndDateTimeUtc = nowUtc.AddDays(2).AddMinutes(30),
            Status = AppointmentStatus.Confirmed,
            CreatedAtUtc = nowUtc
        };
        setupDb.Appointments.Add(appointment);
        await setupDb.SaveChangesAsync();

        DateOnly today = CairoTime.Today();
        DateOnly dateOfBirth = patient.Patient!.DateOfBirth;
        int expectedAge = today.Year - dateOfBirth.Year;
        if (dateOfBirth > today.AddYears(-expectedAge))
        {
            expectedAge--;
        }

        string doctorToken = await IntegrationTestHelpers.LoginAsync(
            client, doctor.Email!, IntegrationTestHelpers.DoctorPassword);
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", doctorToken);

        using HttpResponseMessage doctorResponse =
            await client.GetAsync("/api/v1/appointments/me?page=1&pageSize=100");
        Assert.True(
            doctorResponse.StatusCode == HttpStatusCode.OK,
            await doctorResponse.Content.ReadAsStringAsync());

        PagedResultDto<AppointmentDto>? doctorPage =
            await doctorResponse.Content.ReadFromJsonAsync<PagedResultDto<AppointmentDto>>(JsonOptions);
        Assert.NotNull(doctorPage);

        AppointmentDto? listed = Assert.Single(
            doctorPage!.Items, item => item.AppointmentId == appointment.AppointmentId);
        Assert.Equal(expectedAge, listed.PatientAge);

        string patientToken = await IntegrationTestHelpers.LoginAsync(
            client, patient.Email!, IntegrationTestHelpers.DoctorPassword);
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", patientToken);

        using HttpResponseMessage patientResponse =
            await client.GetAsync("/api/v1/appointments/me?page=1&pageSize=100");
        Assert.True(
            patientResponse.StatusCode == HttpStatusCode.OK,
            await patientResponse.Content.ReadAsStringAsync());

        PagedResultDto<AppointmentDto>? patientPage =
            await patientResponse.Content.ReadFromJsonAsync<PagedResultDto<AppointmentDto>>(JsonOptions);
        Assert.NotNull(patientPage);

        AppointmentDto patientListed = Assert.Single(
            patientPage!.Items, item => item.AppointmentId == appointment.AppointmentId);
        Assert.Null(patientListed.PatientAge);
    }
}
