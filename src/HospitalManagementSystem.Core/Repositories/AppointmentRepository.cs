using HospitalManagementSystem.Data;
using HospitalManagementSystem.Models;
using HospitalManagementSystem.Services;
using Microsoft.EntityFrameworkCore;
using System.Linq.Expressions;

namespace HospitalManagementSystem.Repositories;

public class AppointmentRepository : BaseRepository<Appointment>, IAppointmentRepository
{
    public AppointmentRepository(HmsDbContext context) : base(context)
    {
    }

    public async Task<IReadOnlyList<AppointmentListItem>> ListWithNamesAsync()
        => await Set.AsNoTracking()
                   .OrderByDescending(a => a.AppointmentDateTime)
                   .Select(Project)
                   .ToListAsync();

    public async Task<IReadOnlyList<AppointmentListItem>> SearchWithNamesAsync(string term)
        => await Set.AsNoTracking()
                   .Where(a => a.Patient.FullName.Contains(term)
                               || a.Doctor.FullName.Contains(term)
                               || a.Status.Contains(term)
                               || (a.Notes ?? string.Empty).Contains(term))
                   .OrderByDescending(a => a.AppointmentDateTime)
                   .Select(Project)
                   .ToListAsync();

    public async Task<AppointmentConflict?> FindConflictAsync(
        int doctorId, DateTime dateTime, int windowMinutes, int excludeAppointmentId = 0)
    {
        // Strictly inside the window: an appointment exactly `windowMinutes`
        // away (back-to-back) does NOT conflict, anything closer does.
        var earliest = dateTime.AddMinutes(-windowMinutes);
        var latest = dateTime.AddMinutes(windowMinutes);

        var clash = await Set.AsNoTracking()
            .Where(a => a.DoctorId == doctorId
                        && a.Status == Appointment.StatusScheduled
                        && a.AppointmentDateTime > earliest
                        && a.AppointmentDateTime < latest
                        && a.AppointmentId != excludeAppointmentId)
            .OrderBy(a => a.AppointmentDateTime)
            .Select(a => new
            {
                a.AppointmentId,
                a.AppointmentDateTime,
                a.Status,
                PatientName = a.Patient.FullName
            })
            .FirstOrDefaultAsync();

        return clash is null
            ? null
            : new AppointmentConflict(
                clash.AppointmentId,
                clash.AppointmentDateTime,
                clash.PatientName,
                clash.Status);
    }

    public async Task<AppointmentConflict?> FindPatientOverlapAsync(
        int patientId, DateTime dateTime, int windowMinutes, int excludeAppointmentId = 0)
    {
        var earliest = dateTime.AddMinutes(-windowMinutes);
        var latest = dateTime.AddMinutes(windowMinutes);

        var clash = await Set.AsNoTracking()
            .Where(a => a.PatientId == patientId
                        && a.Status == Appointment.StatusScheduled
                        && a.AppointmentDateTime > earliest
                        && a.AppointmentDateTime < latest
                        && a.AppointmentId != excludeAppointmentId)
            .OrderBy(a => a.AppointmentDateTime)
            .Select(a => new
            {
                a.AppointmentId,
                a.AppointmentDateTime,
                a.Status,
                DoctorName = a.Doctor.FullName
            })
            .FirstOrDefaultAsync();

        return clash is null
            ? null
            : new AppointmentConflict(
                clash.AppointmentId,
                clash.AppointmentDateTime,
                clash.DoctorName,
                clash.Status);
    }

    public async Task<IReadOnlyList<DoctorSlotDto>> GetDoctorDayScheduleAsync(int doctorId, DateTime date)
    {
        var start = date.Date;
        var end = start.AddDays(1);

        return await Set.AsNoTracking()
            .Where(a => a.DoctorId == doctorId
                        && a.AppointmentDateTime >= start
                        && a.AppointmentDateTime < end)
            .OrderBy(a => a.AppointmentDateTime)
            .Select(a => new DoctorSlotDto(
                a.AppointmentId,
                a.AppointmentDateTime,
                a.Patient.FullName,
                a.Status))
            .ToListAsync();
    }

    public Task<bool> PatientExistsAsync(int patientId)
        => Context.Patients.AnyAsync(p => p.PatientId == patientId);

    public Task<bool> DoctorExistsAsync(int doctorId)
        => Context.Doctors.AnyAsync(d => d.DoctorId == doctorId);

    /// <summary>
    /// Single SQL query producing flat grid rows (two inner joins, no
    /// navigation properties materialized). Ordering must happen BEFORE the
    /// projection: EF Core cannot translate OrderBy over a constructor call.
    /// </summary>
    private static Expression<Func<Appointment, AppointmentListItem>> Project = a =>
        new AppointmentListItem(
            a.AppointmentId,
            a.AppointmentDateTime,
            a.Patient.FullName,
            a.PatientId,
            a.Doctor.FullName,
            a.DoctorId,
            a.Status,
            a.Notes);
}
