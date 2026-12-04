
using MediCare.Services.Dtos;
using MediCare.Services.Entities;
using MediCare.Services.Enums;
using MediCare.Services.Interfaces;
using MediCare.Services.Security;
using MediCare.Services.Exceptions;

namespace MediCare.Services.Services
{
    public class MedicalRecordService : IMedicalRecordService
    {
        private readonly IMedicalRecordRepository _medicalRecordRepository;
        private readonly IDoctorRepository _doctorRepository;
        private readonly IPatientRepository _patientRepository;
        private readonly IAppointmentRepository _appointmentRepository;
        private readonly IUnitOfWork _unitOfWork;

        public MedicalRecordService(
            IMedicalRecordRepository medicalRecordRepository,
            IDoctorRepository doctorRepository,
            IPatientRepository patientRepository,
            IAppointmentRepository appointmentRepository,
            IUnitOfWork unitOfWork)
        {
            _medicalRecordRepository = medicalRecordRepository;
            _doctorRepository = doctorRepository;
            _patientRepository = patientRepository;
            _appointmentRepository = appointmentRepository;
            _unitOfWork = unitOfWork;
        }

        public async Task<MedicalRecordDto?> GetByIdAsync(
            int medicalRecordId,
            int currentUserId,
            string currentRole)
        {
            var record = await _medicalRecordRepository
                .GetByIdAsync(medicalRecordId);

            if (record == null)
                return null;

            EnsureCanAccess(record, currentUserId, currentRole);

            return MapToDto(record);
        }

        public async Task<MedicalRecordDto?> GetByAppointmentIdAsync(
            int appointmentId,
            int currentUserId,
            string currentRole)
        {
            var record = await _medicalRecordRepository
                .GetByAppointmentIdAsync(appointmentId);

            if (record == null)
                return null;

            EnsureCanAccess(record, currentUserId, currentRole);

            return MapToDto(record);
        }

        public async Task<IReadOnlyList<MedicalRecordDto>> GetByPatientIdAsync(
            int patientId,
            int currentUserId,
            string currentRole)
        {
            Patient? patient = await _patientRepository.GetByIdWithUserAsync(patientId);

            if (patient == null)
                throw new NotFoundException("Patient not found.");

            if (IsAdmin(currentRole))
            {
                // Admins may read any patient's records.
            }
            else if (IsRole(currentRole, RoleNames.Patient))
            {
                if (patient.UserId != currentUserId)
                    throw new ForbiddenException(
                        "You are not authorized to access this patient's medical records.");
            }
            else if (IsRole(currentRole, RoleNames.Doctor))
            {
                bool canAccess = await _patientRepository
                    .CanDoctorAccessPatientAsync(patientId, currentUserId);

                if (!canAccess)
                    throw new ForbiddenException(
                        "You are not authorized to access this patient's medical records.");
            }
            else
            {
                throw new ForbiddenException(
                    "You are not authorized to access medical records.");
            }

            IReadOnlyList<MedicalRecord> records = await _medicalRecordRepository
                .GetByPatientIdAsync(patientId);

            return records.Select(MapToDto).ToList();
        }

        public async Task<IReadOnlyList<MedicalRecordDto>> GetMyRecordsAsync(
            int currentUserId,
            string currentRole)
        {
            IReadOnlyList<MedicalRecord> records;

            if (IsRole(currentRole, RoleNames.Patient))
            {
                records = await _medicalRecordRepository
                    .GetByPatientUserIdAsync(currentUserId);
            }
            else if (IsRole(currentRole, RoleNames.Doctor))
            {
                records = await _medicalRecordRepository
                    .GetByDoctorUserIdAsync(currentUserId);
            }
            else if (IsAdmin(currentRole))
            {
                records = await _medicalRecordRepository.GetAllAsync();
            }
            else
            {
                throw new ForbiddenException(
                    "You are not authorized to access medical records.");
            }

            return records.Select(MapToDto).ToList();
        }

        public async Task<MedicalRecordDto> CreateAsync(
            int appointmentId,
            int doctorUserId,
            CreateMedicalRecordDto dto)
        {
            if (dto == null)
                throw new BadRequestException("Medical record data is required.");

            string symptoms = RequireText(dto.Symptoms, "Symptoms");
            string diagnosis = RequireText(dto.Diagnosis, "Diagnosis");
            string treatmentNotes = RequireText(dto.TreatmentNotes, "Treatment notes");

            var doctor = await _doctorRepository
                .GetByUserIdAsync(doctorUserId);

            if (doctor == null)
                throw new NotFoundException("Doctor profile not found.");

            var appointment = await _appointmentRepository
                .GetByIdWithDetailsAsync(appointmentId);

            if (appointment == null)
                throw new NotFoundException("Appointment not found.");

            if (appointment.DoctorId != doctor.DoctorId)
                throw new ForbiddenException(
                    "You are not authorized to create a record for this appointment.");

            if (appointment.Status != AppointmentStatus.Confirmed &&
                appointment.Status != AppointmentStatus.Completed)
            {
                throw new BadRequestException(
                    "Medical records can only be created for confirmed or completed appointments.");
            }

            var existingRecord = await _medicalRecordRepository
                .GetByAppointmentIdAsync(appointmentId);

            if (existingRecord != null)
                throw new ConflictException(
                    "A medical record already exists for this appointment.");

            var record = new MedicalRecord
            {
                AppointmentId = appointmentId,
                Symptoms = symptoms,
                Diagnosis = diagnosis,
                TreatmentNotes = treatmentNotes,
                CreatedAtUtc = DateTime.UtcNow
            };

            await _medicalRecordRepository.AddAsync(record);
            await _unitOfWork.SaveChangesAsync();

            MedicalRecord savedRecord = await _medicalRecordRepository
                .GetByIdAsync(record.MedicalRecordId)
                ?? throw new NotFoundException("The created medical record could not be loaded.");

            return MapToDto(savedRecord);
        }

        public async Task<MedicalRecordDto> UpdateAsync(
            int medicalRecordId,
            int currentUserId,
            string currentRole,
            UpdateMedicalRecordDto dto)
        {
            if (dto == null)
                throw new BadRequestException("Medical record data is required.");

            string symptoms = RequireText(dto.Symptoms, "Symptoms");
            string diagnosis = RequireText(dto.Diagnosis, "Diagnosis");
            string treatmentNotes = RequireText(dto.TreatmentNotes, "Treatment notes");

            MedicalRecord? record = await _medicalRecordRepository
                .GetByIdForUpdateAsync(medicalRecordId);

            if (record == null)
                throw new NotFoundException("Medical record not found.");

            EnsureCanWrite(record, currentUserId, currentRole);

            // CreatedAtUtc is an audit value and is never changed by an update.
            record.Symptoms = symptoms;
            record.Diagnosis = diagnosis;
            record.TreatmentNotes = treatmentNotes;

            await _unitOfWork.SaveChangesAsync();

            return MapToDto(record);
        }

        private static void EnsureCanAccess(
            MedicalRecord record,
            int currentUserId,
            string currentRole)
        {
            bool isAuthorized =
                IsAdmin(currentRole)
                ||
                (IsRole(currentRole, RoleNames.Doctor) &&
                 record.Appointment.Doctor.UserId == currentUserId)
                ||
                (IsRole(currentRole, RoleNames.Patient) &&
                 record.Appointment.Patient.UserId == currentUserId);

            if (!isAuthorized)
            {
                throw new ForbiddenException(
                    "You are not authorized to access this medical record.");
            }
        }

        private static void EnsureCanWrite(
            MedicalRecord record,
            int currentUserId,
            string currentRole)
        {
            bool isAuthorized =
                IsAdmin(currentRole)
                ||
                (IsRole(currentRole, RoleNames.Doctor) &&
                 record.Appointment.Doctor.UserId == currentUserId);

            if (!isAuthorized)
            {
                throw new ForbiddenException(
                    "You are not authorized to update this medical record.");
            }
        }

        private static bool IsAdmin(string role)
        {
            return IsRole(role, RoleNames.Admin);
        }

        private static bool IsRole(string role, string expected)
        {
            return string.Equals(role, expected, StringComparison.OrdinalIgnoreCase);
        }

        private static string RequireText(string? value, string fieldName)
        {
            if (string.IsNullOrWhiteSpace(value))
                throw new BadRequestException($"{fieldName} is required.");

            string trimmed = value.Trim();

            if (trimmed.Length > 1000)
                throw new BadRequestException($"{fieldName} cannot exceed 1000 characters.");

            return trimmed;
        }

        private static MedicalRecordDto MapToDto(MedicalRecord record)
        {
            int? currentVersion = record.Prescriptions.Count == 0
                ? null
                : record.Prescriptions.Max(p => p.VersionNumber);

            return new MedicalRecordDto
            {
                MedicalRecordId = record.MedicalRecordId,
                AppointmentId = record.AppointmentId,
                PatientId = record.Appointment.PatientId,
                PatientName = record.Appointment.Patient.User.FullName,
                DoctorId = record.Appointment.DoctorId,
                DoctorName = record.Appointment.Doctor.User.FullName,
                Symptoms = record.Symptoms,
                Diagnosis = record.Diagnosis,
                TreatmentNotes = record.TreatmentNotes,
                CreatedAtUtc = record.CreatedAtUtc,
                Prescriptions = record.Prescriptions
                    .OrderByDescending(p => p.VersionNumber)
                    .Select(p => MapPrescription(p, p.VersionNumber == currentVersion))
                    .ToList()
            };
        }

        private static PrescriptionDto MapPrescription(Prescription prescription, bool isCurrent)
        {
            return new PrescriptionDto
            {
                PrescriptionId = prescription.PrescriptionId,
                MedicalRecordId = prescription.MedicalRecordId,
                VersionNumber = prescription.VersionNumber,
                IsCurrent = isCurrent,
                Notes = prescription.Notes,
                IssuedAtUtc = prescription.IssuedAtUtc,
                Items = prescription.PrescriptionItems
                    .OrderBy(i => i.PrescriptionItemId)
                    .Select(i => new PrescriptionItemDto
                    {
                        PrescriptionItemId = i.PrescriptionItemId,
                        MedicationName = i.MedicationName,
                        Dose = i.Dose,
                        Frequency = i.Frequency,
                        Duration = i.Duration,
                        Instructions = i.Instructions
                    })
                    .ToList()
            };
        }
    }
}
