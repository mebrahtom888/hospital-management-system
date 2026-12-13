namespace HospitalManagementSystem.Models;

/// <summary>
/// Appointment between a patient and a doctor at a specific date/time.
/// </summary>
public class Appointment
{
    public const string StatusScheduled = "Scheduled";
    public const string StatusCompleted = "Completed";
    public const string StatusCancelled = "Cancelled";

    public int AppointmentId { get; set; }

    public int PatientId { get; set; }
    public Patient Patient { get; set; } = null!;

    public int DoctorId { get; set; }
    public Doctor Doctor { get; set; } = null!;

    public DateTime AppointmentDateTime { get; set; }
    public string Status { get; set; } = StatusScheduled;
    public string? Notes { get; set; }
}
