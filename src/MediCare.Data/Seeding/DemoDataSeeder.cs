using MediCare.Services.Entities;
using MediCare.Services.Enums;
using MediCare.Services.Security;
using MediCare.Services.Time;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;

namespace MediCare.Data.Seeding
{
    // Fills a local Development database with deterministic demo data.
    //
    // The seeder is safe to run on every startup:
    //  - users, doctor/patient profiles, weekly schedules and vacations are only
    //    created when they are missing,
    //  - the large appointment history is generated only once (when the demo
    //    patients still have fewer than HistoryThreshold appointments).
    //
    // No migration is needed: it uses the existing tables and columns.
    public class DemoDataSeeder
    {
        private const int HistoryThreshold = 200;

        private readonly AppDbContext _db;
        private readonly UserManager<ApplicationUser> _users;
        private readonly RoleManager<IdentityRole<int>> _roles;
        private readonly IConfiguration _configuration;
        private readonly ILogger<DemoDataSeeder> _logger;

        public DemoDataSeeder(
            AppDbContext db,
            UserManager<ApplicationUser> users,
            RoleManager<IdentityRole<int>> roles,
            IConfiguration configuration,
            ILogger<DemoDataSeeder> logger)
        {
            _db = db;
            _users = users;
            _roles = roles;
            _configuration = configuration;
            _logger = logger;
        }

        private static readonly string[] DoctorNames =
        {
            "Dr. Ahmed Hassan", "Dr. Sara Mostafa", "Dr. Omar Khaled", "Dr. Mona Adel",
            "Dr. Youssef Tarek", "Dr. Nour El-Din", "Dr. Heba Samir", "Dr. Karim Fathy"
        };

        private static readonly string[] Locations =
        {
            "Nasr City, Cairo", "Maadi, Cairo", "Heliopolis, Cairo", "Giza",
            "Dokki, Giza", "New Cairo", "Zamalek, Cairo", "6th of October City"
        };

        // Each approved doctor gets a slightly different weekly clinic.
        private static readonly DayOfWeek[][] DoctorWorkDays =
        {
            new[] { DayOfWeek.Sunday, DayOfWeek.Monday, DayOfWeek.Tuesday, DayOfWeek.Wednesday, DayOfWeek.Thursday },
            new[] { DayOfWeek.Sunday, DayOfWeek.Tuesday, DayOfWeek.Thursday },
            new[] { DayOfWeek.Monday, DayOfWeek.Wednesday, DayOfWeek.Thursday },
            new[] { DayOfWeek.Sunday, DayOfWeek.Monday, DayOfWeek.Wednesday },
            new[] { DayOfWeek.Tuesday, DayOfWeek.Wednesday, DayOfWeek.Thursday },
            new[] { DayOfWeek.Sunday, DayOfWeek.Tuesday, DayOfWeek.Wednesday },
            new[] { DayOfWeek.Monday, DayOfWeek.Tuesday, DayOfWeek.Thursday },
            new[] { DayOfWeek.Sunday, DayOfWeek.Monday, DayOfWeek.Tuesday, DayOfWeek.Wednesday }
        };

        private static readonly (int StartHour, int EndHour)[] DoctorHours =
        {
            (9, 17), (10, 18), (9, 13), (11, 19),
            (9, 16), (10, 14), (12, 20), (8, 15)
        };

        private static readonly string[] PatientNames =
        {
            "Rana Ali", "Mahmoud Saeed", "Salma Gamal", "Ali Hossam",
            "Dina Ashraf", "Tamer Wael", "Farah Nabil", "Hassan Magdy",
            "Yara Essam", "Mohamed Reda", "Aya Khaled", "Ziad Sherif"
        };

        private static readonly string[] Histories =
        {
            "Hypertension", "Type 2 diabetes", "Asthma", "No chronic conditions",
            "Migraine", "Thyroid disorder", "High cholesterol", "Anemia"
        };

        private static readonly string[] Allergies =
        {
            "Penicillin", "None known", "Peanuts", "Dust", "Pollen", "None known",
            "Shellfish", "Lactose intolerance"
        };

        private static readonly string[] Reasons =
        {
            "Routine check-up", "Follow-up visit", "Chest pain", "Skin rash",
            "Headache", "Back pain", "Eye irritation", "Toothache",
            "Persistent cough", "Stomach pain", "Annual physical", "Joint pain"
        };

        private static readonly (string Symptoms, string Diagnosis, string Notes)[] Cases =
        {
            ("Fever, sore throat", "Viral pharyngitis", "Rest, fluids, follow up if symptoms persist."),
            ("Persistent headache", "Tension headache", "Reduce screen time, hydrate, take medication as prescribed."),
            ("Cough and shortness of breath", "Mild asthma flare", "Use inhaler, avoid dust, review in two weeks."),
            ("Skin redness and itching", "Contact dermatitis", "Avoid trigger, apply cream twice daily."),
            ("Lower back pain", "Muscle strain", "Physiotherapy and light stretching."),
            ("Routine diabetes review", "Type 2 diabetes, controlled", "Continue medication, check blood sugar weekly."),
            ("Chest tightness on exertion", "Stable angina", "Cardiology follow-up and stress test recommended."),
            ("Sneezing and watery eyes", "Allergic rhinitis", "Antihistamine as needed, avoid pollen."),
            ("Painful urination", "Urinary tract infection", "Increase fluids, complete the antibiotic course."),
            ("Knee swelling after exercise", "Knee sprain", "Rest, ice, compression; avoid heavy exercise."),
            ("Throbbing tooth pain", "Dental caries", "Dental review and filling required."),
            ("Blurred near vision", "Refractive error", "Eye test and corrective lenses recommended.")
        };

        private static readonly (string Name, string Dose, string Frequency, string Duration)[] Medicines =
        {
            ("Paracetamol", "500 mg", "Every 8 hours", "5 days"),
            ("Amoxicillin", "500 mg", "Every 12 hours", "7 days"),
            ("Ibuprofen", "400 mg", "Twice daily after food", "5 days"),
            ("Salbutamol inhaler", "2 puffs", "When needed", "14 days"),
            ("Hydrocortisone cream", "Thin layer", "Twice daily", "10 days"),
            ("Metformin", "500 mg", "Twice daily with meals", "30 days"),
            ("Amlodipine", "5 mg", "Once daily", "30 days"),
            ("Atorvastatin", "20 mg", "Once daily at night", "30 days"),
            ("Cetirizine", "10 mg", "Once daily", "10 days"),
            ("Naproxen", "250 mg", "Twice daily after food", "7 days")
        };

        public async Task SeedAsync()
        {
            bool demoEnabled =
                bool.TryParse(_configuration["Seed:Demo:Enabled"], out bool enabled) && enabled;

            if (!demoEnabled)
            {
                _logger.LogInformation(
                    "Demo data seeding is disabled. Set Seed:Demo:Enabled=true to enable it.");
                return;
            }

            string demoPassword = _configuration["Seed:Demo:Password"]?.Trim() ?? string.Empty;
            if (demoPassword.Length == 0)
            {
                _logger.LogWarning(
                    "Demo data was skipped because Seed:Demo:Password is not configured. " +
                    "Set it with dotnet user-secrets before enabling demo data.");
                return;
            }

            await EnsureRolesAsync();

            List<Specialization> specializations = await _db.Specializations
                .OrderBy(s => s.SpecializationId)
                .ToListAsync();

            if (specializations.Count == 0)
            {
                _logger.LogWarning("Demo data was skipped because no specializations exist yet.");
                return;
            }

            // ---------- Doctors ----------
            var doctors = new List<Doctor>();
            for (int i = 0; i < DoctorNames.Length; i++)
            {
                ApplicationUser user = await EnsureUserAsync(
                    $"demo.doctor{i + 1}@medicare.test",
                    DoctorNames[i],
                    RoleNames.Doctor,
                    demoPassword);

                Doctor doctor = await EnsureDoctorAsync(
                    user,
                    specializations[i % specializations.Count].SpecializationId,
                    $"EG-{20240 + i}",
                    250 + (i * 50),
                    Locations[i % Locations.Length],
                    DoctorApprovalStatus.Approved);

                doctors.Add(doctor);
            }

            // One pending doctor so the Admin dashboard always has something to review.
            ApplicationUser pendingUser = await EnsureUserAsync(
                "demo.doctor.pending@medicare.test",
                "Dr. Laila Ibrahim",
                RoleNames.Doctor,
                demoPassword);
            await EnsureDoctorAsync(
                pendingUser,
                specializations[0].SpecializationId,
                "EG-29999",
                300,
                "Zamalek, Cairo",
                DoctorApprovalStatus.Pending);

            await _db.SaveChangesAsync();

            // ---------- Patients ----------
            var patients = new List<Patient>();
            for (int i = 0; i < PatientNames.Length; i++)
            {
                ApplicationUser user = await EnsureUserAsync(
                    $"demo.patient{i + 1}@medicare.test",
                    PatientNames[i],
                    RoleNames.Patient,
                    demoPassword);

                Patient patient = await EnsurePatientAsync(user, i);
                patients.Add(patient);
            }

            await _db.SaveChangesAsync();

            List<int> doctorIds = doctors.Select(d => d.DoctorId).ToList();
            List<int> patientIds = patients.Select(p => p.PatientId).ToList();

            // ---------- Weekly schedules + vacations ----------
            for (int i = 0; i < doctors.Count; i++)
            {
                await EnsureSchedulesAsync(doctors[i], i);
            }

            DateOnly todayCairo = CairoTime.Today();
            await EnsureVacationsAsync(doctors, todayCairo);
            await _db.SaveChangesAsync();

            List<DoctorSchedule> schedules = await _db.DoctorSchedules
                .Where(s => doctorIds.Contains(s.DoctorId))
                .ToListAsync();
            List<DoctorVacation> vacations = await _db.DoctorVacations
                .Where(v => doctorIds.Contains(v.DoctorId))
                .ToListAsync();

            // ---------- Appointment history ----------
            int existingAppointments = await _db.Appointments
                .CountAsync(a => patientIds.Contains(a.PatientId));

            if (existingAppointments < HistoryThreshold)
            {
                await GenerateHistoryAsync(doctors, patients, schedules, vacations, todayCairo);
            }

            // ---------- Dashboard top-up for demo.patient1 ----------
            await EnsurePatientDashboardDataAsync();

            // ---------- Medical records + prescriptions ----------
            await EnsureMedicalRecordsAsync(patientIds);

            int appointmentCount = await _db.Appointments.CountAsync(a => patientIds.Contains(a.PatientId));

            _logger.LogInformation(
                "Demo data is ready: {Doctors} doctors, {Patients} patients, {Appointments} appointments.",
                doctors.Count,
                patients.Count,
                appointmentCount);
        }

        private async Task EnsureRolesAsync()
        {
            foreach (string roleName in RoleNames.All)
            {
                if (await _roles.RoleExistsAsync(roleName))
                {
                    continue;
                }

                IdentityResult result = await _roles.CreateAsync(new IdentityRole<int>(roleName));
                if (!result.Succeeded)
                {
                    throw new InvalidOperationException(
                        $"Could not create role '{roleName}': {DescribeErrors(result)}");
                }
            }
        }

        // Creates a demo account or repairs an existing one so login always works.
        private async Task<ApplicationUser> EnsureUserAsync(
            string email,
            string fullName,
            string role,
            string password)
        {
            ApplicationUser? user = await _users.FindByEmailAsync(email);

            if (user == null)
            {
                user = new ApplicationUser
                {
                    UserName = email,
                    Email = email,
                    FullName = fullName,
                    IsActive = true,
                    EmailConfirmed = true
                };

                IdentityResult createResult = await _users.CreateAsync(user, password);
                if (!createResult.Succeeded)
                {
                    throw new InvalidOperationException(
                        $"Could not create demo user {email}: {DescribeErrors(createResult)}");
                }

                _logger.LogInformation("Created demo user {Email}.", email);
            }
            else
            {
                bool changed = false;

                if (!user.EmailConfirmed)
                {
                    user.EmailConfirmed = true;
                    changed = true;
                }

                if (!user.IsActive)
                {
                    user.IsActive = true;
                    changed = true;
                }

                if (!string.Equals(user.FullName, fullName, StringComparison.Ordinal))
                {
                    user.FullName = fullName;
                    changed = true;
                }

                if (changed)
                {
                    await _users.UpdateAsync(user);
                }

                // The demo password lives in configuration. If a local database was
                // created with an older value, reset the fake demo account so every
                // laptop can log in with the same credentials.
                if (!await _users.CheckPasswordAsync(user, password))
                {
                    IdentityResult removeResult = await _users.RemovePasswordAsync(user);
                    if (!removeResult.Succeeded)
                    {
                        throw new InvalidOperationException(
                            $"Could not refresh the password for demo user {email}: {DescribeErrors(removeResult)}");
                    }

                    IdentityResult addResult = await _users.AddPasswordAsync(user, password);
                    if (!addResult.Succeeded)
                    {
                        throw new InvalidOperationException(
                            $"Could not refresh the password for demo user {email}: {DescribeErrors(addResult)}");
                    }

                    _logger.LogInformation("Refreshed the demo password for {Email}.", email);
                }

                // Demo accounts must never stay locked out after repeated failed attempts.
                if (await _users.IsLockedOutAsync(user))
                {
                    await _users.SetLockoutEndDateAsync(user, null);
                }

                await _users.ResetAccessFailedCountAsync(user);
            }

            IList<string> roles = await _users.GetRolesAsync(user);
            if (!roles.Contains(role))
            {
                // The model allows exactly one role per account.
                foreach (string existingRole in roles)
                {
                    await _users.RemoveFromRoleAsync(user, existingRole);
                }

                IdentityResult roleResult = await _users.AddToRoleAsync(user, role);
                if (!roleResult.Succeeded)
                {
                    throw new InvalidOperationException(
                        $"Could not assign role '{role}' to demo user {email}: {DescribeErrors(roleResult)}");
                }
            }

            return user;
        }

        private async Task<Doctor> EnsureDoctorAsync(
            ApplicationUser user,
            int specializationId,
            string licenseNumber,
            decimal consultationFee,
            string location,
            DoctorApprovalStatus approvalStatus)
        {
            Doctor? doctor = await _db.Doctors.FirstOrDefaultAsync(d => d.UserId == user.Id);
            if (doctor != null)
            {
                // Keep existing data (including an Admin's approval decision) as-is.
                return doctor;
            }

            doctor = new Doctor
            {
                UserId = user.Id,
                SpecializationId = specializationId,
                LicenseNumber = licenseNumber,
                ConsultationFee = consultationFee,
                Location = location,
                ApprovalStatus = approvalStatus
            };

            _db.Doctors.Add(doctor);
            return doctor;
        }

        private async Task<Patient> EnsurePatientAsync(ApplicationUser user, int index)
        {
            Patient? patient = await _db.Patients.FirstOrDefaultAsync(p => p.UserId == user.Id);
            if (patient != null)
            {
                return patient;
            }

            patient = new Patient
            {
                UserId = user.Id,
                DateOfBirth = new DateOnly(1980 + (index * 3) % 25, 1 + index % 12, 5 + index),
                Gender = index % 2 == 0 ? Gender.Female : Gender.Male,
                MedicalHistory = Histories[index % Histories.Length],
                Allergies = Allergies[index % Allergies.Length]
            };

            _db.Patients.Add(patient);
            return patient;
        }

        private async Task EnsureSchedulesAsync(Doctor doctor, int index)
        {
            DayOfWeek[] workDays = DoctorWorkDays[index % DoctorWorkDays.Length];
            (int startHour, int endHour) = DoctorHours[index % DoctorHours.Length];

            List<DoctorSchedule> existing = await _db.DoctorSchedules
                .Where(s => s.DoctorId == doctor.DoctorId)
                .ToListAsync();

            foreach (DayOfWeek day in workDays)
            {
                if (existing.Any(s => s.DayOfWeek == day))
                {
                    continue;
                }

                _db.DoctorSchedules.Add(new DoctorSchedule
                {
                    DoctorId = doctor.DoctorId,
                    DayOfWeek = day,
                    StartTime = new TimeOnly(startHour, 0),
                    EndTime = new TimeOnly(endHour, 0),
                    SlotLengthMinutes = 30,
                    IsAvailable = true
                });
            }
        }

        private async Task EnsureVacationsAsync(List<Doctor> doctors, DateOnly today)
        {
            if (doctors.Count < 7)
            {
                return;
            }

            await EnsureVacationAsync(doctors[1], today.AddDays(-45), today.AddDays(-42), "Annual leave");
            await EnsureVacationAsync(doctors[3], today.AddDays(10), today.AddDays(13), "Medical conference");
            await EnsureVacationAsync(doctors[4], today.AddDays(-20), today.AddDays(-18), "Family trip");
            await EnsureVacationAsync(doctors[5], today.AddDays(-100), today.AddDays(-97), "Sick leave");
            await EnsureVacationAsync(doctors[6], today.AddDays(4), today.AddDays(6), "Personal leave");
        }

        private async Task EnsureVacationAsync(Doctor doctor, DateOnly start, DateOnly end, string reason)
        {
            bool exists = await _db.DoctorVacations.AnyAsync(v =>
                v.DoctorId == doctor.DoctorId
                && v.StartDate == start
                && v.EndDate == end);

            if (exists)
            {
                return;
            }

            _db.DoctorVacations.Add(new DoctorVacation
            {
                DoctorId = doctor.DoctorId,
                StartDate = start,
                EndDate = end,
                Reason = reason
            });
        }

        // Builds six months of history plus two weeks of upcoming visits.
        private async Task GenerateHistoryAsync(
            List<Doctor> doctors,
            List<Patient> patients,
            List<DoctorSchedule> schedules,
            List<DoctorVacation> vacations,
            DateOnly todayCairo)
        {
            var random = new Random(20261205);
            DateTime nowUtc = DateTime.UtcNow;
            DateOnly startDate = todayCairo.AddMonths(-6);
            DateOnly endDate = todayCairo.AddDays(14);

            List<int> doctorIds = doctors.Select(d => d.DoctorId).ToList();
            List<int> patientIds = patients.Select(p => p.PatientId).ToList();

            HashSet<(int DoctorId, DateTime StartUtc)> usedSlots = (await _db.Appointments
                .Where(a => doctorIds.Contains(a.DoctorId))
                .Select(a => new { a.DoctorId, a.StartDateTimeUtc })
                .ToListAsync())
                .Select(row => (row.DoctorId, row.StartDateTimeUtc))
                .ToHashSet();

            HashSet<(int PatientId, DateTime StartUtc)> usedPatientSlots = (await _db.Appointments
                .Where(a => patientIds.Contains(a.PatientId))
                .Select(a => new { a.PatientId, a.StartDateTimeUtc })
                .ToListAsync())
                .Select(row => (row.PatientId, row.StartDateTimeUtc))
                .ToHashSet();

            var appointments = new List<Appointment>();

            foreach (Doctor doctor in doctors)
            {
                List<DoctorSchedule> doctorSchedules = schedules
                    .Where(s => s.DoctorId == doctor.DoctorId && s.IsAvailable)
                    .ToList();

                if (doctorSchedules.Count == 0)
                {
                    continue;
                }

                List<DoctorVacation> doctorVacations = vacations
                    .Where(v => v.DoctorId == doctor.DoctorId)
                    .ToList();

                for (DateOnly date = startDate; date <= endDate; date = date.AddDays(1))
                {
                    if (IsWeekend(date) || IsOnVacation(doctorVacations, date))
                    {
                        continue;
                    }

                    foreach (DoctorSchedule schedule in doctorSchedules)
                    {
                        if (schedule.DayOfWeek != date.DayOfWeek)
                        {
                            continue;
                        }

                        int slotLength = schedule.SlotLengthMinutes;
                        if (slotLength <= 0)
                        {
                            continue;
                        }

                        int startMinutes = schedule.StartTime.Hour * 60 + schedule.StartTime.Minute;
                        int endMinutes = schedule.EndTime.Hour * 60 + schedule.EndTime.Minute;

                        for (int minute = startMinutes; minute + slotLength <= endMinutes; minute += slotLength)
                        {
                            // Roughly 0.045 of all possible slots are used, which gives
                            // several hundred appointments spread over the whole period.
                            if (random.NextDouble() > 0.045)
                            {
                                continue;
                            }

                            TimeOnly localTime = new TimeOnly(minute / 60, minute % 60);
                            DateTime startUtc = CairoTime.ToUtc(date, localTime);

                            if (!usedSlots.Add((doctor.DoctorId, startUtc)))
                            {
                                continue;
                            }

                            Patient patient = patients[random.Next(patients.Count)];
                            if (!usedPatientSlots.Add((patient.PatientId, startUtc)))
                            {
                                continue;
                            }

                            AppointmentStatus status;
                            string? rejectionReason = null;
                            DateTime createdAtUtc;

                            if (startUtc < nowUtc)
                            {
                                createdAtUtc = startUtc
                                    .AddDays(-random.Next(1, 7))
                                    .AddMinutes(-random.Next(0, 240));

                                int roll = random.Next(100);
                                if (roll < 72)
                                {
                                    status = AppointmentStatus.Completed;
                                }
                                else if (roll < 84)
                                {
                                    status = AppointmentStatus.Cancelled;
                                }
                                else if (roll < 94)
                                {
                                    status = AppointmentStatus.NoShow;
                                }
                                else
                                {
                                    status = AppointmentStatus.Rejected;
                                    rejectionReason = "The doctor was not available at this time.";
                                }
                            }
                            else
                            {
                                int roll = random.Next(100);
                                if (roll < 55)
                                {
                                    status = AppointmentStatus.Confirmed;
                                    createdAtUtc = nowUtc
                                        .AddDays(-random.Next(0, 3))
                                        .AddHours(-random.Next(0, 12));
                                }
                                else if (roll < 82)
                                {
                                    status = AppointmentStatus.Pending;
                                    createdAtUtc = nowUtc.AddHours(-random.Next(0, 20));
                                }
                                else if (roll < 92)
                                {
                                    status = AppointmentStatus.Cancelled;
                                    createdAtUtc = nowUtc.AddDays(-random.Next(0, 2));
                                }
                                else
                                {
                                    status = AppointmentStatus.Rejected;
                                    rejectionReason = "The doctor was not available at this time.";
                                    createdAtUtc = nowUtc.AddDays(-random.Next(0, 2));
                                }
                            }

                            appointments.Add(new Appointment
                            {
                                DoctorId = doctor.DoctorId,
                                PatientId = patient.PatientId,
                                AppointmentDate = date,
                                StartDateTimeUtc = startUtc,
                                EndDateTimeUtc = startUtc.AddMinutes(slotLength),
                                Status = status,
                                Reason = Reasons[random.Next(Reasons.Length)],
                                RejectionReason = rejectionReason,
                                CreatedAtUtc = createdAtUtc
                            });
                        }
                    }
                }
            }

            _db.Appointments.AddRange(appointments);
            await _db.SaveChangesAsync();

            _logger.LogInformation("Generated {Count} demo appointments.", appointments.Count);
        }

        // demo.patient1 always gets one confirmed and one pending upcoming visit,
        // plus at least five completed visits across three doctors for the dashboard.
        private async Task EnsurePatientDashboardDataAsync()
        {
            ApplicationUser? user = await _users.FindByEmailAsync("demo.patient1@medicare.test");
            if (user == null)
            {
                return;
            }

            Patient? patient = await _db.Patients.FirstOrDefaultAsync(p => p.UserId == user.Id);
            if (patient == null)
            {
                return;
            }

            List<Doctor> doctors = await _db.Doctors
                .Where(d => d.ApprovalStatus == DoctorApprovalStatus.Approved)
                .OrderBy(d => d.DoctorId)
                .Take(4)
                .ToListAsync();

            if (doctors.Count < 3)
            {
                return;
            }

            List<int> doctorIds = doctors.Select(d => d.DoctorId).ToList();

            List<DoctorSchedule> schedules = await _db.DoctorSchedules
                .Where(s => doctorIds.Contains(s.DoctorId))
                .ToListAsync();

            List<DoctorVacation> vacations = await _db.DoctorVacations
                .Where(v => doctorIds.Contains(v.DoctorId))
                .ToListAsync();

            List<Appointment> appointments = await _db.Appointments
                .Where(a => a.PatientId == patient.PatientId)
                .ToListAsync();

            HashSet<(int DoctorId, DateTime StartUtc)> busy = (await _db.Appointments
                .Where(a => doctorIds.Contains(a.DoctorId))
                .Select(a => new { a.DoctorId, a.StartDateTimeUtc })
                .ToListAsync())
                .Select(row => (row.DoctorId, row.StartDateTimeUtc))
                .ToHashSet();

            DateTime nowUtc = DateTime.UtcNow;
            DateOnly todayCairo = CairoTime.Today();

            EnsureUpcomingAppointment(
                patient, doctors[0], AppointmentStatus.Confirmed,
                schedules, vacations, busy, appointments, nowUtc, todayCairo);

            EnsureUpcomingAppointment(
                patient, doctors[1], AppointmentStatus.Pending,
                schedules, vacations, busy, appointments, nowUtc, todayCairo);

            await _db.SaveChangesAsync();

            List<Appointment> completed = appointments
                .Where(a => a.Status == AppointmentStatus.Completed)
                .OrderByDescending(a => a.StartDateTimeUtc)
                .ToList();

            HashSet<int> seenDoctorIds = completed.Select(a => a.DoctorId).ToHashSet();
            int visitsToAdd = Math.Max(0, 5 - completed.Count);
            int missingDoctors = Math.Max(0, 3 - seenDoctorIds.Count);
            int totalToAdd = Math.Max(visitsToAdd, missingDoctors);

            int fallbackIndex = 0;
            for (int i = 0; i < totalToAdd; i++)
            {
                Doctor doctor = doctors.FirstOrDefault(d => !seenDoctorIds.Contains(d.DoctorId))
                    ?? doctors[fallbackIndex++ % doctors.Count];

                DateTime? slot = FindFreeSlot(
                    doctor.DoctorId,
                    schedules.Where(s => s.DoctorId == doctor.DoctorId),
                    vacations.Where(v => v.DoctorId == doctor.DoctorId).ToList(),
                    todayCairo.AddDays(-7),
                    todayCairo.AddDays(-120),
                    busy,
                    forward: false);

                if (slot == null)
                {
                    continue;
                }

                DateTime startUtc = slot.Value;
                var visit = new Appointment
                {
                    DoctorId = doctor.DoctorId,
                    PatientId = patient.PatientId,
                    AppointmentDate = CairoTime.DateFromUtc(startUtc),
                    StartDateTimeUtc = startUtc,
                    EndDateTimeUtc = startUtc.AddMinutes(30),
                    Status = AppointmentStatus.Completed,
                    Reason = "Follow-up visit",
                    CreatedAtUtc = startUtc.AddDays(-3)
                };

                _db.Appointments.Add(visit);
                appointments.Add(visit);
                seenDoctorIds.Add(doctor.DoctorId);
            }

            await _db.SaveChangesAsync();
        }

        private void EnsureUpcomingAppointment(
            Patient patient,
            Doctor doctor,
            AppointmentStatus status,
            List<DoctorSchedule> schedules,
            List<DoctorVacation> vacations,
            HashSet<(int DoctorId, DateTime StartUtc)> busy,
            List<Appointment> appointments,
            DateTime nowUtc,
            DateOnly todayCairo)
        {
            DateOnly windowStart = todayCairo.AddDays(3);
            DateOnly windowEnd = todayCairo.AddDays(14);

            Appointment? existing = appointments
                .Where(a => a.Status == status && a.StartDateTimeUtc > nowUtc)
                .OrderBy(a => a.StartDateTimeUtc)
                .FirstOrDefault(a =>
                {
                    DateOnly day = CairoTime.DateFromUtc(a.StartDateTimeUtc);
                    return day >= windowStart && day <= windowEnd;
                });

            if (existing != null)
            {
                // A pending request older than 24h would be auto-cancelled on the next query.
                if (status == AppointmentStatus.Pending && existing.CreatedAtUtc < nowUtc.AddHours(-23))
                {
                    existing.CreatedAtUtc = nowUtc;
                }

                return;
            }

            DateTime? slot = FindFreeSlot(
                doctor.DoctorId,
                schedules.Where(s => s.DoctorId == doctor.DoctorId),
                vacations.Where(v => v.DoctorId == doctor.DoctorId).ToList(),
                windowStart,
                windowEnd,
                busy,
                forward: true);

            if (slot == null)
            {
                return;
            }

            DateTime startUtc = slot.Value;
            var appointment = new Appointment
            {
                DoctorId = doctor.DoctorId,
                PatientId = patient.PatientId,
                AppointmentDate = CairoTime.DateFromUtc(startUtc),
                StartDateTimeUtc = startUtc,
                EndDateTimeUtc = startUtc.AddMinutes(30),
                Status = status,
                Reason = status == AppointmentStatus.Pending ? "Follow-up visit" : "Routine check-up",
                CreatedAtUtc = status == AppointmentStatus.Pending ? nowUtc : nowUtc.AddDays(-2)
            };

            _db.Appointments.Add(appointment);
            appointments.Add(appointment);
        }

        private async Task EnsureMedicalRecordsAsync(List<int> patientIds)
        {
            List<Appointment> completed = await _db.Appointments
                .Where(a => patientIds.Contains(a.PatientId) && a.Status == AppointmentStatus.Completed)
                .ToListAsync();

            if (completed.Count == 0)
            {
                return;
            }

            List<int> appointmentIds = completed.Select(a => a.AppointmentId).ToList();
            HashSet<int> recordedAppointmentIds = (await _db.MedicalRecords
                .Where(r => appointmentIds.Contains(r.AppointmentId))
                .Select(r => r.AppointmentId)
                .ToListAsync())
                .ToHashSet();

            var random = new Random(20261206);
            int created = 0;

            foreach (Appointment appointment in completed)
            {
                if (recordedAppointmentIds.Contains(appointment.AppointmentId))
                {
                    continue;
                }

                (string symptoms, string diagnosis, string notes) = Cases[random.Next(Cases.Length)];

                var items = new List<PrescriptionItem>();
                int itemCount = random.Next(1, 3);
                for (int i = 0; i < itemCount; i++)
                {
                    (string name, string dose, string frequency, string duration) = Medicines[random.Next(Medicines.Length)];
                    items.Add(new PrescriptionItem
                    {
                        MedicationName = name,
                        Dose = dose,
                        Frequency = frequency,
                        Duration = duration,
                        Instructions = "Finish the full course."
                    });
                }

                var record = new MedicalRecord
                {
                    AppointmentId = appointment.AppointmentId,
                    Symptoms = symptoms,
                    Diagnosis = diagnosis,
                    TreatmentNotes = notes,
                    CreatedAtUtc = appointment.EndDateTimeUtc,
                    Prescriptions = new List<Prescription>
                    {
                        new Prescription
                        {
                            VersionNumber = 1,
                            Notes = "Take as directed.",
                            IssuedAtUtc = appointment.EndDateTimeUtc,
                            PrescriptionItems = items
                        }
                    }
                };

                // A few records get a second version so the versioning UI has data too.
                if (created % 9 == 0)
                {
                    (string name, string dose, string frequency, string duration) = Medicines[random.Next(Medicines.Length)];
                    record.Prescriptions.Add(new Prescription
                    {
                        VersionNumber = 2,
                        Notes = "Dose adjusted after follow-up.",
                        IssuedAtUtc = appointment.EndDateTimeUtc.AddHours(1),
                        PrescriptionItems = new List<PrescriptionItem>
                        {
                            new PrescriptionItem
                            {
                                MedicationName = name,
                                Dose = dose,
                                Frequency = frequency,
                                Duration = duration,
                                Instructions = "Follow the updated dose."
                            }
                        }
                    });
                }

                _db.MedicalRecords.Add(record);
                created++;
            }

            await _db.SaveChangesAsync();

            if (created > 0)
            {
                _logger.LogInformation("Created {Count} demo medical records.", created);
            }
        }

        private static DateTime? FindFreeSlot(
            int doctorId,
            IEnumerable<DoctorSchedule> schedules,
            IReadOnlyCollection<DoctorVacation> vacations,
            DateOnly startDate,
            DateOnly endDate,
            HashSet<(int DoctorId, DateTime StartUtc)> busy,
            bool forward)
        {
            DateOnly date = startDate;

            while (forward ? date <= endDate : date >= endDate)
            {
                if (!IsWeekend(date) && !IsOnVacation(vacations, date))
                {
                    foreach (DoctorSchedule schedule in schedules)
                    {
                        if (!schedule.IsAvailable || schedule.DayOfWeek != date.DayOfWeek)
                        {
                            continue;
                        }

                        int slotLength = schedule.SlotLengthMinutes;
                        if (slotLength <= 0)
                        {
                            continue;
                        }

                        int startMinutes = schedule.StartTime.Hour * 60 + schedule.StartTime.Minute;
                        int endMinutes = schedule.EndTime.Hour * 60 + schedule.EndTime.Minute;

                        for (int minute = startMinutes; minute + slotLength <= endMinutes; minute += slotLength)
                        {
                            TimeOnly localTime = new TimeOnly(minute / 60, minute % 60);
                            DateTime startUtc = CairoTime.ToUtc(date, localTime);

                            if (busy.Add((doctorId, startUtc)))
                            {
                                return startUtc;
                            }
                        }
                    }
                }

                date = forward ? date.AddDays(1) : date.AddDays(-1);
            }

            return null;
        }

        private static bool IsWeekend(DateOnly date)
        {
            return date.DayOfWeek == DayOfWeek.Friday || date.DayOfWeek == DayOfWeek.Saturday;
        }

        private static bool IsOnVacation(IEnumerable<DoctorVacation> vacations, DateOnly date)
        {
            return vacations.Any(v => date >= v.StartDate && date <= v.EndDate);
        }

        private static string DescribeErrors(IdentityResult result)
        {
            return string.Join(", ", result.Errors.Select(e => e.Code));
        }
    }
}
