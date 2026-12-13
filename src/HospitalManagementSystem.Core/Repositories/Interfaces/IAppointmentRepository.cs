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

    Task<bool> PatientExistsAsync(int patientId);

    Task<bool> DoctorExistsAsync(int doctorId);
}
