namespace HospitalManagementSystem.Models;

/// <summary>
/// Hospital admission of a patient.
/// DischargeDate is null while the patient is still admitted.
/// </summary>
public class Admission
{
    public int AdmissionId { get; set; }

    public int PatientId { get; set; }
    public Patient Patient { get; set; } = null!;

    public DateTime AdmissionDate { get; set; }
    public DateTime? DischargeDate { get; set; }
    public string Ward { get; set; } = string.Empty;
    public string RoomNumber { get; set; } = string.Empty;
    public string? Notes { get; set; }

    public bool IsActive => DischargeDate is null;
}
