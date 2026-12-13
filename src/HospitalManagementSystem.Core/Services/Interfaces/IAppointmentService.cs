using HospitalManagementSystem.Models;
using HospitalManagementSystem.Utilities;

namespace HospitalManagementSystem.Services;

/// <summary>
/// Business logic for appointments, including the doctor conflict rule:
/// a new or rescheduled slot must be at least
/// <see cref="AppConfig.AppointmentConflictMinutes"/> minutes away from every
/// other Scheduled appointment of the same doctor.
/// </summary>
public interface IAppointmentService
{
    /// <summary>All appointments (patient + doctor names), newest first.</summary>
    Task<IReadOnlyList<AppointmentListItem>> GetAllAsync();

    /// <summary>Search by patient name, doctor name, status or notes.</summary>
    Task<IReadOnlyList<AppointmentListItem>> SearchAsync(string? term);

    /// <summary>Patients for the selection dropdown (ordered by name).</summary>
    Task<IReadOnlyList<SelectionOption>> GetPatientsAsync();

    /// <summary>Doctors for the selection dropdown (ordered by name).</summary>
    Task<IReadOnlyList<SelectionOption>> GetDoctorsAsync();

    /// <summary>
    /// Validates and inserts (isNew) or reschedules an existing appointment.
    /// The 30-minute conflict rule is enforced on both paths.
    /// </summary>
    Task<ServiceResult<Appointment>> SaveAsync(Appointment appointment, bool isNew);

    /// <summary>Moves a Scheduled appointment to Completed or Cancelled.</summary>
    Task<ServiceResult> ChangeStatusAsync(int appointmentId, string newStatus);
}
