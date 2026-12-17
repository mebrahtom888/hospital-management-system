namespace HospitalManagementSystem.Services;

/// <summary>
/// Flat row shown in the appointments grid (patient and doctor names are
/// resolved in SQL so navigation properties are never bound to the UI).
/// </summary>
public record AppointmentListItem(
    int AppointmentId,
    DateTime AppointmentDateTime,
    string PatientName,
    int PatientId,
    string DoctorName,
    int DoctorId,
    string Status,
    string? Notes);

/// <summary>
/// A Scheduled appointment of the same doctor that blocks a new/rescheduled
/// slot under the 30-minute rule.
/// </summary>
public record AppointmentConflict(
    int AppointmentId,
    DateTime AppointmentDateTime,
    string PatientName,
    string Status);

/// <summary>Scheduled or historical slot on a doctor's day schedule.</summary>
public record DoctorSlotDto(
    int AppointmentId,
    DateTime AppointmentDateTime,
    string PatientName,
    string Status);
