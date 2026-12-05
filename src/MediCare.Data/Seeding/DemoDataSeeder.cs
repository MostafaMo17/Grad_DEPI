using MediCare.Services.Entities;
using MediCare.Services.Enums;
using MediCare.Services.Security;
using MediCare.Services.Time;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace MediCare.Data.Seeding
{
    // Fills the database with demo data (doctors, patients, appointments, records, prescriptions).
    // Runs only once: if any demo user already exists it does nothing. No migration needed.
    public class DemoDataSeeder
    {
        private const string DemoPassword = "Demo@12345";
        private readonly AppDbContext _db;
        private readonly UserManager<ApplicationUser> _users;
        private readonly ILogger<DemoDataSeeder> _logger;

        public DemoDataSeeder(AppDbContext db, UserManager<ApplicationUser> users, ILogger<DemoDataSeeder> logger)
        {
            _db = db;
            _users = users;
            _logger = logger;
        }

        public async Task SeedAsync()
        {
            if (await _users.FindByEmailAsync("demo.patient1@medicare.test") is not null)
            {
                _logger.LogInformation("Demo data already exists. Checking the patient dashboard data.");
                await EnsurePatientDashboardDataAsync();
                return;
            }

            var specs = await _db.Specializations.OrderBy(s => s.SpecializationId).ToListAsync();
            if (specs.Count == 0) return;

            // ---------- Doctors ----------
            var doctorNames = new[]
            {
                "Dr. Ahmed Hassan", "Dr. Sara Mostafa", "Dr. Omar Khaled", "Dr. Mona Adel",
                "Dr. Youssef Tarek", "Dr. Nour El-Din", "Dr. Heba Samir", "Dr. Karim Fathy"
            };
            var locations = new[] { "Nasr City, Cairo", "Maadi, Cairo", "Heliopolis, Cairo", "Giza", "Dokki, Giza", "New Cairo" };
            var doctors = new List<Doctor>();
            for (int i = 0; i < doctorNames.Length; i++)
            {
                var user = await CreateUserAsync($"demo.doctor{i + 1}@medicare.test", doctorNames[i], RoleNames.Doctor);
                var doctor = new Doctor
                {
                    UserId = user.Id,
                    SpecializationId = specs[i % specs.Count].SpecializationId,
                    LicenseNumber = $"EG-{20240 + i}",
                    ConsultationFee = 250 + (i * 50),
                    Location = locations[i % locations.Length],
                    ApprovalStatus = DoctorApprovalStatus.Approved
                };
                _db.Doctors.Add(doctor);
                doctors.Add(doctor);
            }
            // one pending doctor so the admin has something to approve
            var pendingUser = await CreateUserAsync("demo.doctor.pending@medicare.test", "Dr. Laila Ibrahim", RoleNames.Doctor);
            _db.Doctors.Add(new Doctor
            {
                UserId = pendingUser.Id,
                SpecializationId = specs[0].SpecializationId,
                LicenseNumber = "EG-29999",
                ConsultationFee = 300,
                Location = "Zamalek, Cairo",
                ApprovalStatus = DoctorApprovalStatus.Pending
            });
            await _db.SaveChangesAsync();

            // Weekly clinic hours: Sunday to Thursday, 09:00-17:00 local (Cairo, UTC+2 => 07:00-15:00 UTC)
            foreach (var d in doctors)
            {
                foreach (var day in new[] { DayOfWeek.Sunday, DayOfWeek.Monday, DayOfWeek.Tuesday, DayOfWeek.Wednesday, DayOfWeek.Thursday })
                {
                    _db.DoctorSchedules.Add(new DoctorSchedule
                    {
                        DoctorId = d.DoctorId,
                        DayOfWeek = day,
                        StartTime = new TimeOnly(9, 0),
                        EndTime = new TimeOnly(17, 0),
                        SlotLengthMinutes = 30,
                        IsAvailable = true
                    });
                }
            }

            // ---------- Patients ----------
            var patientNames = new[]
            {
                "Rana Ali", "Mahmoud Saeed", "Salma Gamal", "Ali Hossam", "Dina Ashraf", "Tamer Wael",
                "Farah Nabil", "Hassan Magdy", "Yara Essam", "Mohamed Reda", "Aya Khaled", "Ziad Sherif"
            };
            var histories = new[] { "Hypertension", "Type 2 diabetes", "Asthma", "No chronic conditions", "Migraine", "Thyroid disorder" };
            var allergies = new[] { "Penicillin", "None known", "Peanuts", "Dust", "Pollen", "None known" };
            var patients = new List<Patient>();
            for (int i = 0; i < patientNames.Length; i++)
            {
                var user = await CreateUserAsync($"demo.patient{i + 1}@medicare.test", patientNames[i], RoleNames.Patient);
                var patient = new Patient
                {
                    UserId = user.Id,
                    DateOfBirth = new DateOnly(1980 + (i * 3) % 25, 1 + i % 12, 5 + i),
                    Gender = i % 2 == 0 ? Gender.Female : Gender.Male,
                    MedicalHistory = histories[i % histories.Length],
                    Allergies = allergies[i % allergies.Length]
                };
                _db.Patients.Add(patient);
                patients.Add(patient);
            }
            await _db.SaveChangesAsync();

            // ---------- Appointments ----------
            var reasons = new[] { "Routine check-up", "Follow-up visit", "Chest pain", "Skin rash", "Headache", "Back pain", "Eye irritation", "Toothache" };
            var diagnoses = new[]
            {
                ("Fever, sore throat", "Viral pharyngitis", "Rest, fluids, follow up if symptoms persist."),
                ("Persistent headache", "Tension headache", "Reduce screen time, hydrate, take medication as prescribed."),
                ("Cough and shortness of breath", "Mild asthma flare", "Use inhaler, avoid dust, review in two weeks."),
                ("Skin redness and itching", "Contact dermatitis", "Avoid trigger, apply cream twice daily."),
                ("Lower back pain", "Muscle strain", "Physiotherapy and light stretching.")
            };
            var meds = new[]
            {
                ("Paracetamol", "500 mg", "Every 8 hours", "5 days"),
                ("Amoxicillin", "500 mg", "Every 12 hours", "7 days"),
                ("Ibuprofen", "400 mg", "Twice daily after food", "5 days"),
                ("Salbutamol inhaler", "2 puffs", "When needed", "14 days"),
                ("Hydrocortisone cream", "Thin layer", "Twice daily", "10 days")
            };

            var rnd = new Random(42);
            var today = DateTime.UtcNow.Date;
            var appointments = new List<Appointment>();
            var usedSlots = new HashSet<(int, DateTime)>();

            for (int n = 0; n < 60; n++)
            {
                var doctor = doctors[rnd.Next(doctors.Count)];
                var patient = patients[rnd.Next(patients.Count)];
                int dayOffset = rnd.Next(-30, 15);
                var date = today.AddDays(dayOffset);
                if (date.DayOfWeek == DayOfWeek.Friday || date.DayOfWeek == DayOfWeek.Saturday) continue;

                var start = date.AddHours(7).AddMinutes(30 * rnd.Next(0, 15)); // 07:00-14:00 UTC start
                if (!usedSlots.Add((doctor.DoctorId, start))) continue;

                AppointmentStatus status;
                if (dayOffset < 0)
                {
                    int r = rnd.Next(100);
                    status = r < 70 ? AppointmentStatus.Completed
                           : r < 82 ? AppointmentStatus.Cancelled
                           : r < 92 ? AppointmentStatus.NoShow
                           : AppointmentStatus.Rejected;
                }
                else
                {
                    int r = rnd.Next(100);
                    status = r < 55 ? AppointmentStatus.Confirmed : r < 90 ? AppointmentStatus.Pending : AppointmentStatus.Rejected;
                }

                appointments.Add(new Appointment
                {
                    DoctorId = doctor.DoctorId,
                    PatientId = patient.PatientId,
                    AppointmentDate = DateOnly.FromDateTime(start),
                    StartDateTimeUtc = start,
                    EndDateTimeUtc = start.AddMinutes(30),
                    Status = status,
                    Reason = reasons[rnd.Next(reasons.Length)],
                    RejectionReason = status == AppointmentStatus.Rejected ? "Doctor unavailable at this time." : null,
                    CreatedAtUtc = start.AddDays(-rnd.Next(1, 6))
                });
            }
            _db.Appointments.AddRange(appointments);
            await _db.SaveChangesAsync();

            // ---------- Medical records + prescriptions for completed visits ----------
            foreach (var a in appointments.Where(x => x.Status == AppointmentStatus.Completed))
            {
                var d = diagnoses[rnd.Next(diagnoses.Length)];
                var record = new MedicalRecord
                {
                    AppointmentId = a.AppointmentId,
                    Symptoms = d.Item1,
                    Diagnosis = d.Item2,
                    TreatmentNotes = d.Item3,
                    CreatedAtUtc = a.EndDateTimeUtc
                };
                _db.MedicalRecords.Add(record);
                await _db.SaveChangesAsync();

                var m = meds[rnd.Next(meds.Length)];
                var prescription = new Prescription
                {
                    MedicalRecordId = record.MedicalRecordId,
                    VersionNumber = 1,
                    Notes = "Take as directed.",
                    IssuedAtUtc = a.EndDateTimeUtc,
                    PrescriptionItems = new List<PrescriptionItem>
                    {
                        new PrescriptionItem
                        {
                            MedicationName = m.Item1,
                            Dose = m.Item2,
                            Frequency = m.Item3,
                            Duration = m.Item4,
                            Instructions = "Finish the full course."
                        }
                    }
                };
                _db.Prescriptions.Add(prescription);
            }
            await _db.SaveChangesAsync();

            _logger.LogInformation("Demo data seeded: {Doctors} doctors, {Patients} patients, {Appointments} appointments.",
                doctors.Count, patients.Count, appointments.Count);

            await EnsurePatientDashboardDataAsync();
        }

        // Idempotent top-up for demo.patient1 so the home dashboard always has real data:
        // one confirmed + one pending visit, five completed visits across three doctors,
        // and a medical record with a prescription for each of those visits.
        private async Task EnsurePatientDashboardDataAsync()
        {
            ApplicationUser? user = await _users.FindByEmailAsync("demo.patient1@medicare.test");
            if (user == null) return;

            Patient? patient = await _db.Patients.FirstOrDefaultAsync(p => p.UserId == user.Id);
            if (patient == null) return;

            List<Doctor> doctors = await _db.Doctors
                .Where(d => d.ApprovalStatus == DoctorApprovalStatus.Approved)
                .OrderBy(d => d.DoctorId)
                .Take(4)
                .ToListAsync();
            if (doctors.Count < 3) return;

            List<Appointment> appointments = await _db.Appointments
                .Where(a => a.PatientId == patient.PatientId)
                .ToListAsync();

            List<int> doctorIds = doctors.Select(d => d.DoctorId).ToList();
            var takenSlots = await _db.Appointments
                .Where(a => doctorIds.Contains(a.DoctorId))
                .Select(a => new { a.DoctorId, a.StartDateTimeUtc })
                .ToListAsync();
            HashSet<(int, DateTime)> busy = takenSlots
                .Select(slot => (slot.DoctorId, slot.StartDateTimeUtc))
                .ToHashSet();

            DateTime nowUtc = DateTime.UtcNow;
            DateOnly todayCairo = CairoTime.Today();

            // Two upcoming visits in the 3-14 day window: one confirmed, one still pending.
            EnsureUpcomingAppointment(
                patient, doctors[0], AppointmentStatus.Confirmed,
                MoveToWorkday(todayCairo.AddDays(5)), new TimeOnly(10, 0),
                nowUtc, busy, appointments);
            EnsureUpcomingAppointment(
                patient, doctors[1], AppointmentStatus.Pending,
                MoveToWorkday(todayCairo.AddDays(9)), new TimeOnly(11, 0),
                nowUtc, busy, appointments);

            await _db.SaveChangesAsync();

            // Completed visits, newest first. Add visits when the patient has too few
            // or when they have not seen at least three different doctors.
            List<Appointment> completed = appointments
                .Where(a => a.Status == AppointmentStatus.Completed)
                .OrderByDescending(a => a.StartDateTimeUtc)
                .ToList();

            HashSet<int> seenDoctorIds = completed.Select(a => a.DoctorId).ToHashSet();
            int visitsToAdd = Math.Max(0, 5 - completed.Count);
            int doctorsToAdd = doctors.Count(d => !seenDoctorIds.Contains(d.DoctorId));
            doctorsToAdd = Math.Min(doctorsToAdd, 3 - seenDoctorIds.Count);
            int totalToAdd = Math.Max(visitsToAdd, Math.Max(0, doctorsToAdd));

            int nextDoctor = 0;
            for (int i = 0; i < totalToAdd; i++)
            {
                // Prefer a doctor the patient has not visited yet.
                Doctor doctor = doctors.FirstOrDefault(d => !seenDoctorIds.Contains(d.DoctorId))
                    ?? doctors[nextDoctor % doctors.Count];
                nextDoctor++;

                DateOnly pastDay = MoveToWorkday(todayCairo.AddDays(-18 - (i * 13)));
                DateTime start = FindFreeSlot(
                    doctor.DoctorId,
                    CairoTime.ToUtc(pastDay, new TimeOnly(9 + (i % 6), 0)),
                    busy);

                var visit = new Appointment
                {
                    DoctorId = doctor.DoctorId,
                    PatientId = patient.PatientId,
                    AppointmentDate = CairoTime.DateFromUtc(start),
                    StartDateTimeUtc = start,
                    EndDateTimeUtc = start.AddMinutes(30),
                    Status = AppointmentStatus.Completed,
                    Reason = "Follow-up visit",
                    CreatedAtUtc = start.AddDays(-3)
                };

                _db.Appointments.Add(visit);
                appointments.Add(visit);
                seenDoctorIds.Add(doctor.DoctorId);
            }

            await _db.SaveChangesAsync();

            // Add a record and a prescription to the newest completed visits that miss them.
            List<Appointment> recentCompleted = appointments
                .Where(a => a.Status == AppointmentStatus.Completed)
                .OrderByDescending(a => a.StartDateTimeUtc)
                .Take(6)
                .ToList();

            List<int> recentIds = recentCompleted.Select(a => a.AppointmentId).ToList();
            HashSet<int> recordedAppointmentIds = (await _db.MedicalRecords
                .Where(r => recentIds.Contains(r.AppointmentId))
                .Select(r => r.AppointmentId)
                .ToListAsync()).ToHashSet();

            var cases = new[]
            {
                ("Fever, sore throat", "Viral pharyngitis", "Rest, fluids, follow up if symptoms persist."),
                ("Persistent headache", "Tension headache", "Reduce screen time, hydrate, take medication as prescribed."),
                ("Cough and shortness of breath", "Mild asthma flare", "Use inhaler, avoid dust, review in two weeks."),
                ("Skin redness and itching", "Contact dermatitis", "Avoid trigger, apply cream twice daily."),
                ("Lower back pain", "Muscle strain", "Physiotherapy and light stretching."),
                ("Routine diabetes review", "Type 2 diabetes, controlled", "Continue medication, check blood sugar weekly.")
            };
            var medicines = new[]
            {
                ("Paracetamol", "500 mg", "Every 8 hours", "5 days"),
                ("Amoxicillin", "500 mg", "Every 12 hours", "7 days"),
                ("Ibuprofen", "400 mg", "Twice daily after food", "5 days"),
                ("Salbutamol inhaler", "2 puffs", "When needed", "14 days"),
                ("Hydrocortisone cream", "Thin layer", "Twice daily", "10 days"),
                ("Metformin", "500 mg", "Twice daily with meals", "30 days")
            };

            int caseIndex = 0;
            foreach (Appointment visit in recentCompleted)
            {
                if (recordedAppointmentIds.Contains(visit.AppointmentId)) continue;

                (string Symptoms, string Diagnosis, string Notes) item = cases[caseIndex % cases.Length];
                (string Name, string Dose, string Frequency, string Duration) medicine = medicines[caseIndex % medicines.Length];
                caseIndex++;

                var record = new MedicalRecord
                {
                    AppointmentId = visit.AppointmentId,
                    Symptoms = item.Symptoms,
                    Diagnosis = item.Diagnosis,
                    TreatmentNotes = item.Notes,
                    CreatedAtUtc = visit.EndDateTimeUtc
                };
                _db.MedicalRecords.Add(record);
                await _db.SaveChangesAsync();

                _db.Prescriptions.Add(new Prescription
                {
                    MedicalRecordId = record.MedicalRecordId,
                    VersionNumber = 1,
                    Notes = "Take as directed.",
                    IssuedAtUtc = visit.EndDateTimeUtc,
                    PrescriptionItems = new List<PrescriptionItem>
                    {
                        new PrescriptionItem
                        {
                            MedicationName = medicine.Name,
                            Dose = medicine.Dose,
                            Frequency = medicine.Frequency,
                            Duration = medicine.Duration,
                            Instructions = "Finish the full course."
                        }
                    }
                });
            }

            await _db.SaveChangesAsync();
            _logger.LogInformation("Patient dashboard demo data is ready for demo.patient1@medicare.test.");
        }

        private void EnsureUpcomingAppointment(
            Patient patient,
            Doctor doctor,
            AppointmentStatus status,
            DateOnly preferredDate,
            TimeOnly time,
            DateTime nowUtc,
            HashSet<(int, DateTime)> busy,
            List<Appointment> appointments)
        {
            DateOnly todayCairo = CairoTime.Today();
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
                // A pending request older than 24h would be expired by the API on the next query.
                if (status == AppointmentStatus.Pending && existing.CreatedAtUtc < nowUtc.AddHours(-23))
                {
                    existing.CreatedAtUtc = nowUtc;
                }

                return;
            }

            DateTime start = FindFreeSlot(doctor.DoctorId, CairoTime.ToUtc(preferredDate, time), busy);
            var appointment = new Appointment
            {
                DoctorId = doctor.DoctorId,
                PatientId = patient.PatientId,
                AppointmentDate = CairoTime.DateFromUtc(start),
                StartDateTimeUtc = start,
                EndDateTimeUtc = start.AddMinutes(30),
                Status = status,
                Reason = status == AppointmentStatus.Pending ? "Follow-up visit" : "Routine check-up",
                CreatedAtUtc = status == AppointmentStatus.Pending ? nowUtc : nowUtc.AddDays(-2)
            };

            _db.Appointments.Add(appointment);
            appointments.Add(appointment);
        }

        private static DateTime FindFreeSlot(int doctorId, DateTime startUtc, HashSet<(int, DateTime)> busy)
        {
            DateTime candidate = startUtc;

            // 30-minute slots, keep moving until the doctor is free.
            for (int i = 0; i < 14 && !busy.Add((doctorId, candidate)); i++)
            {
                candidate = candidate.AddMinutes(30);
            }

            return candidate;
        }

        private static DateOnly MoveToWorkday(DateOnly date)
        {
            while (date.DayOfWeek == DayOfWeek.Friday || date.DayOfWeek == DayOfWeek.Saturday)
            {
                date = date.AddDays(1);
            }

            return date;
        }

        private async Task<ApplicationUser> CreateUserAsync(string email, string fullName, string role)
        {
            var user = new ApplicationUser
            {
                UserName = email,
                Email = email,
                FullName = fullName,
                IsActive = true,
                EmailConfirmed = true
            };
            var result = await _users.CreateAsync(user, DemoPassword);
            if (!result.Succeeded)
                throw new InvalidOperationException(
                    $"Could not create demo user {email}: {string.Join(", ", result.Errors.Select(e => e.Code))}");
            await _users.AddToRoleAsync(user, role);
            return user;
        }
    }
}
