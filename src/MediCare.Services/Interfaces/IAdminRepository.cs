using System.Collections.Generic;
using System.Threading.Tasks;
using MediCare.Services.Dtos;
using MediCare.Services.Entities;
using MediCare.Services.Enums;

namespace MediCare.Services.Interfaces
{
    public interface IAdminRepository
    {
        Task<PagedResultDto<DoctorListItemDto>> GetDoctorsAsync(
            DoctorApprovalStatus? status, string? search, int page, int pageSize);

        Task<DoctorListItemDto?> GetDoctorAsync(int doctorId);

        // Tracked entity, used when the status changes.
        Task<Doctor?> GetDoctorForUpdateAsync(int doctorId);

        Task SaveChangesAsync();

        Task<PagedResultDto<PatientListItemDto>> GetPatientsAsync(string? search, int page, int pageSize);

        Task<List<SpecializationListItemDto>> GetSpecializationsAsync();

        Task<bool> SpecializationExistsAsync(string name);

        Task AddSpecializationAsync(Specialization specialization);
    }
}