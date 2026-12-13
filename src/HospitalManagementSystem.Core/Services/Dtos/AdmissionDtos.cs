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
}
