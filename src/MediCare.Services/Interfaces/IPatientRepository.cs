using MediCare.Services.Entities;
using System;
using System.Collections.Generic;
using System.Text;

namespace MediCare.Services.Interfaces
{
    public interface IPatientRepository
    {
        // Return the patient profile if it belongs to this user account, or null.
        Task<Patient?> GetByUserIdAsync(int userId);

        // Read-only profile including the linked account details.
        Task<Patient?> GetByUserIdWithUserAsync(int userId);

        // Tracked profile used when the patient updates their own data.
        Task<Patient?> GetByUserIdForUpdateAsync(int userId);

        // Read-only profile for Admin/Doctor staff lookups.
        Task<Patient?> GetByIdWithUserAsync(int patientId);

        // A doctor may only see patients they have (or had) an appointment with.
        Task<bool> CanDoctorAccessPatientAsync(int patientId, int doctorUserId);

        Task AddAsync(Patient patient);
    }
}
