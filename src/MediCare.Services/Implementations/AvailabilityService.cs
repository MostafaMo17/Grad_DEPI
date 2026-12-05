using MediCare.Services.Dtos;
using MediCare.Services.Entities;
using MediCare.Services.Enums;
using MediCare.Services.Exceptions;
using MediCare.Services.Interfaces;
using MediCare.Services.Rules;
using MediCare.Services.Time;

namespace MediCare.Services.Implementations
{
    public class AvailabilityService : IAvailabilityService
    {
        private const int MaxRangeDays = 31;   
        private const int MinYear = 2000;      // only to avoid date overflow errors
        private const int MaxYear = 2100;

        private readonly IDoctorRepository _doctorRepository;
        private readonly IDoctorScheduleRepository _scheduleRepository;
        private readonly IDoctorVacationRepository _vacationRepository;
        private readonly IAppointmentRepository _appointmentRepository;

        public AvailabilityService(
            IDoctorRepository doctorRepository,
            IDoctorScheduleRepository scheduleRepository,
            IDoctorVacationRepository vacationRepository,
            IAppointmentRepository appointmentRepository)
        {
            _doctorRepository = doctorRepository;
            _scheduleRepository = scheduleRepository;
            _vacationRepository = vacationRepository;
            _appointmentRepository = appointmentRepository;
        }

        public async Task<AvailabilityDto> GetAvailabilityAsync(int doctorId, DateOnly from, DateOnly to)
        {
            ValidateRange(from, to);

            Doctor? doctor = await _doctorRepository.GetByIdAsync(doctorId);

            // only approved and active doctors are visible to patients
            if (doctor == null
                || doctor.ApprovalStatus != DoctorApprovalStatus.Approved
                || !doctor.User.IsActive)
            {
                throw new NotFoundException("The doctor was not found.");
            }

            DateTime nowUtc = DateTime.UtcNow;
            DateTime pendingCreatedAfterUtc = nowUtc.AddHours(-AppointmentRules.PendingResponseHours);
            DateTime rangeStartUtc = CairoTime.StartOfDayUtc(from);
            DateTime rangeEndUtc = CairoTime.StartOfDayUtc(to.AddDays(1));

            List<DoctorSchedule> schedules = await _scheduleRepository.GetByDoctorIdAsync(doctor.DoctorId);
            List<DoctorVacation> vacations = await _vacationRepository.GetOverlappingAsync(doctor.DoctorId, from, to);
            List<Appointment> blocking = await _appointmentRepository.GetBlockingAsync(
                doctor.DoctorId, rangeStartUtc, rangeEndUtc, nowUtc, pendingCreatedAfterUtc);

            List<AvailabilitySlotDto> slots = new List<AvailabilitySlotDto>();

            for (DateOnly date = from; date <= to; date = date.AddDays(1))
            {
                if (IsOnVacation(vacations, date))
                {
                    continue;
                }

                foreach (DoctorSchedule schedule in schedules)
                {
                    if (!schedule.IsAvailable || schedule.DayOfWeek != date.DayOfWeek)
                    {
                        continue;
                    }

                    foreach (AvailabilitySlotDto slot in CutWindowIntoSlots(date, schedule))
                    {
                        if (slot.StartDateTimeUtc <= nowUtc)
                        {
                            continue; // a slot in the past cannot be booked
                        }

                        if (OverlapsAnyAppointment(blocking, slot.StartDateTimeUtc, slot.EndDateTimeUtc))
                        {
                            continue;
                        }

                        slots.Add(slot);
                    }
                }
            }

            AvailabilityDto result = new AvailabilityDto
            {
                DoctorId = doctor.DoctorId,
                From = from,
                To = to,
                Slots = slots.OrderBy(s => s.StartDateTimeUtc)
                    .DistinctBy(s => s.StartDateTimeUtc)
                    .ToList()
            };

            return result;
        }

        public async Task<AvailabilitySlotDto?> FindScheduledSlotAsync(int doctorId, DateTime startUtc)
        {
            DateOnly date = CairoTime.DateFromUtc(startUtc);

            List<DoctorVacation> vacations = await _vacationRepository.GetOverlappingAsync(doctorId, date, date);
            if (IsOnVacation(vacations, date))
            {
                return null;
            }

            List<DoctorSchedule> schedules = await _scheduleRepository.GetByDoctorIdAsync(doctorId);

            foreach (DoctorSchedule schedule in schedules)
            {
                if (!schedule.IsAvailable || schedule.DayOfWeek != date.DayOfWeek)
                {
                    continue;
                }

                foreach (AvailabilitySlotDto slot in CutWindowIntoSlots(date, schedule))
                {
                    if (slot.StartDateTimeUtc == startUtc)
                    {
                        return slot;
                    }
                }
            }

            return null;
        }

        // Cuts one working window (for example 09:00-12:00) into slots: start + k * slot length 
        private static List<AvailabilitySlotDto> CutWindowIntoSlots(DateOnly date, DoctorSchedule schedule)
        {
            List<AvailabilitySlotDto> slots = new List<AvailabilitySlotDto>();

            int slotLength = schedule.SlotLengthMinutes;
            if (slotLength <= 0)
            {
                return slots; 
            }

            int startMinutes = schedule.StartTime.Hour * 60 + schedule.StartTime.Minute;
            int endMinutes = schedule.EndTime.Hour * 60 + schedule.EndTime.Minute;

            for (int minute = startMinutes; minute + slotLength <= endMinutes; minute += slotLength)
            {
                TimeOnly localTime = new TimeOnly(minute / 60, minute % 60);
                DateTime startUtc = CairoTime.ToUtc(date, localTime);

                slots.Add(new AvailabilitySlotDto
                {
                    StartDateTimeUtc = startUtc,
                    EndDateTimeUtc = startUtc.AddMinutes(slotLength)
                });
            }

            return slots;
        }

        private static bool IsOnVacation(List<DoctorVacation> vacations, DateOnly date)
        {
            foreach (DoctorVacation vacation in vacations)
            {
                if (date >= vacation.StartDate && date <= vacation.EndDate)
                {
                    return true;
                }
            }

            return false;
        }

        private static bool OverlapsAnyAppointment(List<Appointment> appointments, DateTime startUtc, DateTime endUtc)
        {
            foreach (Appointment appointment in appointments)
            {
                if (appointment.StartDateTimeUtc < endUtc && appointment.EndDateTimeUtc > startUtc)
                {
                    return true;
                }
            }

            return false;
        }

        private static void ValidateRange(DateOnly from, DateOnly to)
        {
            if (from.Year < MinYear || from.Year > MaxYear)
            {
                throw new BadRequestException("The 'from' date is required and must look like 2026-12-06.");
            }

            if (to.Year < MinYear || to.Year > MaxYear)
            {
                throw new BadRequestException("The 'to' date is required and must look like 2026-12-06.");
            }

            if (to < from)
            {
                throw new BadRequestException("The 'to' date cannot be before the 'from' date.");
            }

            int days = to.DayNumber - from.DayNumber + 1;
            if (days > MaxRangeDays)
            {
                throw new BadRequestException("The date range cannot be longer than " + MaxRangeDays + " days.");
            }
        }
    }
}