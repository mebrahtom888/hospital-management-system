namespace HospitalManagementSystem.Services;

/// <summary>
/// Flat row shown in the doctors grid (avoids binding navigation properties
/// such as Department and Appointments directly to DataGridView).
/// </summary>
public record DoctorListItem(
    int DoctorId,
    string FullName,
    string Specialization,
    string PhoneNumber,
    string Email,
    int DepartmentId,
    string DepartmentName);
