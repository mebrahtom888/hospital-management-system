namespace HospitalManagementSystem.Services;

/// <summary>
/// Flat row shown in the departments grid. Carries the doctor count so the
/// form can explain why a department cannot be deleted.
/// </summary>
public record DepartmentListItem(
    int DepartmentId,
    string Name,
    string? Location,
    string? Description,
    int DoctorCount);
