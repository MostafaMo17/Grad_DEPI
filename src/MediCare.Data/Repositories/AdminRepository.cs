using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using MediCare.Services.Dtos;
using MediCare.Services.Entities;
using MediCare.Services.Enums;
using MediCare.Services.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace MediCare.Data.Repositories
{
    public class AdminRepository : IAdminRepository
    {
        private readonly AppDbContext _dbContext;

        public AdminRepository(AppDbContext dbContext)
        {
            _dbContext = dbContext;
        }

        public async Task<PagedResultDto<DoctorListItemDto>> GetDoctorsAsync(
            DoctorApprovalStatus? status, string? search, int page, int pageSize)
        {
            var query = _dbContext.Doctors.AsNoTracking().AsQueryable();

            if (status != null)
            {
                query = query.Where(d => d.ApprovalStatus == status.Value);
            }

            if (!string.IsNullOrWhiteSpace(search))
            {
                string term = search.Trim();
                query = query.Where(d =>
                    d.User.FullName.Contains(term) ||
                    (d.User.Email ?? string.Empty).Contains(term));
            }

            int totalCount = await query.CountAsync();

            List<DoctorListItemDto> items = await query
                .OrderBy(d => d.User.FullName)
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .Select(d => new DoctorListItemDto
                {
                    DoctorId = d.DoctorId,
                    FullName = d.User.FullName,
                    Email = d.User.Email ?? string.Empty,
                    Specialization = d.Specialization.Name,
                    LicenseNumber = d.LicenseNumber,
                    YearsOfExperience = d.YearsOfExperience,
                    ConsultationFee = d.ConsultationFee,
                    Location = d.Location,
                    ApprovalStatus = d.ApprovalStatus
                })
                .ToListAsync();

            return new PagedResultDto<DoctorListItemDto>
            {
                Items = items,
                Page = page,
                PageSize = pageSize,
                TotalCount = totalCount
            };
        }

        public async Task<DoctorListItemDto?> GetDoctorAsync(int doctorId)
        {
            return await _dbContext.Doctors
                .AsNoTracking()
                .Where(d => d.DoctorId == doctorId)
                .Select(d => new DoctorListItemDto
                {
                    DoctorId = d.DoctorId,
                    FullName = d.User.FullName,
                    Email = d.User.Email ?? string.Empty,
                    Specialization = d.Specialization.Name,
                    LicenseNumber = d.LicenseNumber,
                    YearsOfExperience = d.YearsOfExperience,
                    ConsultationFee = d.ConsultationFee,
                    Location = d.Location,
                    ApprovalStatus = d.ApprovalStatus
                })
                .FirstOrDefaultAsync();
        }

        public async Task<Doctor?> GetDoctorForUpdateAsync(int doctorId)
        {
            return await _dbContext.Doctors
                .FirstOrDefaultAsync(d => d.DoctorId == doctorId);
        }

        public async Task SaveChangesAsync()
        {
            await _dbContext.SaveChangesAsync();
        }

        public async Task<PagedResultDto<PatientListItemDto>> GetPatientsAsync(
            string? search, int page, int pageSize)
        {
            var query = _dbContext.Patients.AsNoTracking().AsQueryable();

            if (!string.IsNullOrWhiteSpace(search))
            {
                string term = search.Trim();
                query = query.Where(p =>
                    p.User.FullName.Contains(term) ||
                    (p.User.Email ?? string.Empty).Contains(term));
            }

            int totalCount = await query.CountAsync();

            var rows = await query
                .OrderBy(p => p.User.FullName)
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .Select(p => new
                {
                    p.PatientId,
                    p.User.FullName,
                    p.User.Email,
                    p.DateOfBirth,
                    p.Gender,
                    AppointmentCount = p.Appointments.Count
                })
                .ToListAsync();

            var items = rows
                .Select(r => new PatientListItemDto
                {
                    PatientId = r.PatientId,
                    FullName = r.FullName,
                    Email = r.Email ?? string.Empty,
                    DateOfBirth = r.DateOfBirth,
                    Gender = r.Gender.ToString(),
                    AppointmentCount = r.AppointmentCount
                })
                .ToList();

            return new PagedResultDto<PatientListItemDto>
            {
                Items = items,
                Page = page,
                PageSize = pageSize,
                TotalCount = totalCount
            };
        }

        public async Task<List<SpecializationListItemDto>> GetSpecializationsAsync()
        {
            var rows = await _dbContext.Specializations
                .AsNoTracking()
                .Select(s => new SpecializationListItemDto
                {
                    SpecializationId = s.SpecializationId,
                    Name = s.Name,
                    DoctorCount = s.Doctors.Count
                })
                .ToListAsync();

            return rows.OrderBy(r => r.Name).ToList();
        }

        public async Task<bool> SpecializationExistsAsync(string name)
        {
            string normalized = name.Trim().ToLower();
            return await _dbContext.Specializations
                .AnyAsync(s => s.Name.Trim().ToLower() == normalized);
        }

        public async Task AddSpecializationAsync(Specialization specialization)
        {
            _dbContext.Specializations.Add(specialization);
            await _dbContext.SaveChangesAsync();
        }
    }
}