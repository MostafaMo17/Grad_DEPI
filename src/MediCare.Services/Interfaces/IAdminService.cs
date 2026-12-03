using System.Collections.Generic;
using System.Threading.Tasks;
using MediCare.Services.Dtos;

namespace MediCare.Services.Interfaces
{
    public interface IAdminService
    {
        Task<PagedResultDto<DoctorListItemDto>> GetDoctorsAsync(string? status, string? search, int page, int pageSize);

        Task<DoctorListItemDto> ApproveDoctorAsync(int doctorId);

        Task<DoctorListItemDto> RejectDoctorAsync(int doctorId, string? reason);

        Task<PagedResultDto<PatientListItemDto>> GetPatientsAsync(string? search, int page, int pageSize);

        Task<List<SpecializationListItemDto>> GetSpecializationsAsync();

        Task<SpecializationListItemDto> CreateSpecializationAsync(string? name);
    }
}