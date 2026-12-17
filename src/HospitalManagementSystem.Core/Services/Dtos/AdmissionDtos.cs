namespace HospitalManagementSystem.Services;

/// <summary>
/// Flat row shown in the admissions grid. <see cref="IsActive"/> drives the
/// edit/discharge rules; <see cref="Status"/> is the display text.
/// </summary>
public record AdmissionListItem(
    int AdmissionId,
    int PatientId,
    string PatientName,
    DateTime AdmissionDate,
    DateTime? DischargeDate,
    string Ward,
    string RoomNumber,
    string? Notes,
    bool IsActive)
{
    public string Status => IsActive ? "Active" : "Discharged";

    /// <summary>Inclusive length of stay in days (minimum 1 day while admitted).</summary>
    public int DaysAdmitted
    {
        get
        {
            var end = (DischargeDate ?? DateTime.Now).Date;
            var days = (end - AdmissionDate.Date).Days + 1;
            return Math.Max(1, days);
        }
    }
}
