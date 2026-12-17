using HospitalManagementSystem.Models;
using HospitalManagementSystem.Services;

namespace HospitalManagementSystem.Repositories;

public interface IAppointmentRepository : IRepository<Appointment>
{
    /// <summary>Grid list with patient/doctor names resolved in SQL, newest first.</summary>
    Task<IReadOnlyList<AppointmentListItem>> ListWithNamesAsync();

    /// <summary>Search by patient name, doctor name, status or notes.</summary>
    Task<IReadOnlyList<AppointmentListItem>> SearchWithNamesAsync(string term);

    /// <summary>
    /// A Scheduled appointment of the same doctor strictly inside
    /// (dateTime - windowMinutes, dateTime + windowMinutes), excluding the
    /// appointment being edited. Returns null when the slot is free.
    /// </summary>
    Task<AppointmentConflict?> FindConflictAsync(
        int doctorId, DateTime dateTime, int windowMinutes, int excludeAppointmentId = 0);

    /// <summary>
    /// Scheduled appointment of the same patient inside the conflict window (for UI warnings).
    /// </summary>
    Task<AppointmentConflict?> FindPatientOverlapAsync(
        int patientId, DateTime dateTime, int windowMinutes, int excludeAppointmentId = 0);

    /// <summary>All appointments for one doctor on a given calendar day, ordered by time.</summary>
    Task<IReadOnlyList<DoctorSlotDto>> GetDoctorDayScheduleAsync(int doctorId, DateTime date);

    Task<bool> PatientExistsAsync(int patientId);

    Task<bool> DoctorExistsAsync(int doctorId);
}
