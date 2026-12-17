using System.Data.Common;
using HospitalManagementSystem.Models;
using HospitalManagementSystem.Repositories;
using HospitalManagementSystem.Utilities;
using Microsoft.EntityFrameworkCore;

namespace HospitalManagementSystem.Services;

public class AppointmentService : IAppointmentService
{
    private readonly IAppointmentRepository _appointments;
    private readonly IPatientRepository _patients;
    private readonly IDoctorRepository _doctors;

    public AppointmentService(
        IAppointmentRepository appointments,
        IPatientRepository patients,
        IDoctorRepository doctors)
    {
        _appointments = appointments;
        _patients = patients;
        _doctors = doctors;
    }

    public Task<IReadOnlyList<AppointmentListItem>> GetAllAsync()
        => _appointments.ListWithNamesAsync();

    public async Task<IReadOnlyList<AppointmentListItem>> SearchAsync(string? term)
    {
        return string.IsNullOrWhiteSpace(term)
            ? await _appointments.ListWithNamesAsync()
            : await _appointments.SearchWithNamesAsync(term.Trim());
    }

    public async Task<IReadOnlyList<SelectionOption>> GetPatientsAsync()
    {
        var patients = await _patients.ListAsync();
        return patients.Select(p => new SelectionOption(p.PatientId, p.FullName)).ToList();
    }

    public async Task<IReadOnlyList<SelectionOption>> GetDoctorsAsync()
    {
        var doctors = await _doctors.ListAsync();
        return doctors.Select(d => new SelectionOption(d.DoctorId, d.FullName)).ToList();
    }

    public Task<IReadOnlyList<DoctorSlotDto>> GetDoctorDayScheduleAsync(int doctorId, DateTime date)
        => _appointments.GetDoctorDayScheduleAsync(doctorId, date);

    public Task<AppointmentConflict?> FindPatientOverlapAsync(
        int patientId, DateTime dateTime, int excludeAppointmentId = 0)
        => _appointments.FindPatientOverlapAsync(
            patientId, dateTime, AppConfig.AppointmentConflictMinutes, excludeAppointmentId);

    public async Task<ServiceResult<Appointment>> SaveAsync(Appointment appointment, bool isNew)
    {
        var validationError = Validate(appointment, isNew);
        if (validationError is not null)
        {
            return ServiceResult<Appointment>.Fail(validationError);
        }

        appointment.Notes = string.IsNullOrWhiteSpace(appointment.Notes)
            ? null
            : appointment.Notes.Trim();

        try
        {
            // Foreign keys are Restrict, so check existence first to give a
            // friendly message instead of a raw SQL foreign-key error.
            if (!await _appointments.PatientExistsAsync(appointment.PatientId))
            {
                return ServiceResult<Appointment>.Fail("The selected patient no longer exists.");
            }

            if (!await _appointments.DoctorExistsAsync(appointment.DoctorId))
            {
                return ServiceResult<Appointment>.Fail("The selected doctor no longer exists.");
            }

            if (isNew)
            {
                appointment.Status = Appointment.StatusScheduled;
            }
            else
            {
                var existing = await _appointments.FindAsync(appointment.AppointmentId);
                if (existing is null)
                {
                    return ServiceResult<Appointment>.Fail(
                        "This appointment no longer exists - it may have been cancelled by another user.");
                }

                if (existing.Status != Appointment.StatusScheduled)
                {
                    return ServiceResult<Appointment>.Fail(
                        $"Only Scheduled appointments can be edited. This one is {existing.Status} " +
                        "and is kept as a historical record.");
                }

                appointment.Status = existing.Status; // stays Scheduled
            }

            // ---- The core rule: 30-minute buffer per doctor --------------------
            var window = AppConfig.AppointmentConflictMinutes;
            var conflict = await _appointments.FindConflictAsync(
                appointment.DoctorId,
                appointment.AppointmentDateTime,
                window,
                excludeAppointmentId: isNew ? 0 : appointment.AppointmentId);

            if (conflict is not null)
            {
                return ServiceResult<Appointment>.Fail(BuildConflictMessage(conflict, window));
            }

            if (isNew)
            {
                await _appointments.AddAsync(appointment);
            }
            else
            {
                var existing = await _appointments.FindAsync(appointment.AppointmentId);
                existing!.PatientId = appointment.PatientId;
                existing.DoctorId = appointment.DoctorId;
                existing.AppointmentDateTime = appointment.AppointmentDateTime;
                existing.Notes = appointment.Notes;
            }

            await _appointments.SaveChangesAsync();
            AppLogger.Audit(isNew ? "Appointment.Create" : "Appointment.Reschedule",
                $"appointmentId={appointment.AppointmentId} patientId={appointment.PatientId} doctorId={appointment.DoctorId} at='{appointment.AppointmentDateTime:yyyy-MM-dd HH:mm}'");
            return ServiceResult<Appointment>.Ok(appointment);
        }
        catch (DbUpdateException ex)
        {
            return ServiceResult<Appointment>.Fail(DbErrorHelper.Database(ex));
        }
        catch (DbException ex)
        {
            return ServiceResult<Appointment>.Fail(DbErrorHelper.Connection(ex));
        }
    }

    public async Task<ServiceResult> ChangeStatusAsync(int appointmentId, string newStatus)
    {
        if (newStatus is not (Appointment.StatusCompleted or Appointment.StatusCancelled))
        {
            return ServiceResult.Fail("Status must be Completed or Cancelled.");
        }

        try
        {
            var appointment = await _appointments.FindAsync(appointmentId);
            if (appointment is null)
            {
                return ServiceResult.Fail("This appointment no longer exists.");
            }

            if (appointment.Status != Appointment.StatusScheduled)
            {
                return ServiceResult.Fail(
                    $"Only Scheduled appointments can change status. This one is already {appointment.Status}.");
            }

            appointment.Status = newStatus;
            await _appointments.SaveChangesAsync();
            AppLogger.Audit("Appointment.Status", $"appointmentId={appointmentId} status='{newStatus}'");
            return ServiceResult.Ok();
        }
        catch (DbUpdateException ex)
        {
            return ServiceResult.Fail(DbErrorHelper.Database(ex));
        }
        catch (DbException ex)
        {
            return ServiceResult.Fail(DbErrorHelper.Connection(ex));
        }
    }

    // ------------------------------------------------------------------ rules

    private static string BuildConflictMessage(AppointmentConflict conflict, int windowMinutes)
    {
        return "The doctor is not available at that time.\n\n" +
               $"A Scheduled appointment already exists within {windowMinutes} minutes:\n" +
               $"  • {conflict.AppointmentDateTime:yyyy-MM-dd HH:mm} with {conflict.PatientName}\n\n" +
               $"Appointments for the same doctor must be at least {windowMinutes} minutes apart " +
               "(back-to-back slots of exactly " + windowMinutes + " minutes are allowed).";
    }

    private static string? Validate(Appointment a, bool isNew)
    {
        if (a.PatientId <= 0)
        {
            return "Please select a patient.";
        }

        if (a.DoctorId <= 0)
        {
            return "Please select a doctor.";
        }

        if (a.AppointmentDateTime == default)
        {
            return "Appointment date and time are required.";
        }

        if (a.AppointmentDateTime.Year < 1900 || a.AppointmentDateTime.Year > 2100)
        {
            return "Appointment date must be between 1900 and 2100.";
        }

        if (!isNew && a.Status is not (Appointment.StatusScheduled
            or Appointment.StatusCompleted or Appointment.StatusCancelled))
        {
            return "Invalid appointment status.";
        }

        if (a.Notes is not null && a.Notes.Trim().Length > 500)
        {
            return "Notes cannot exceed 500 characters.";
        }

        return null;
    }
}
