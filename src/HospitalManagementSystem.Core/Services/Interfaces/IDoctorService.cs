using HospitalManagementSystem.Models;
using HospitalManagementSystem.Utilities;

namespace HospitalManagementSystem.Services;

/// <summary>
/// Business logic for doctor records and the department dropdown they use.
/// </summary>
public interface IDoctorService
{
    /// <summary>All doctors with department names, ordered by name.</summary>
    Task<IReadOnlyList<DoctorListItem>> GetAllAsync();

    /// <summary>Search by name, specialization, phone, email or department.</summary>
    Task<IReadOnlyList<DoctorListItem>> SearchAsync(string? term);

    /// <summary>Departments for the selection dropdown (ordered by name).</summary>
    Task<IReadOnlyList<Department>> GetDepartmentsAsync();

    Task<ServiceResult<Doctor>> SaveAsync(Doctor doctor, bool isNew);

    /// <summary>Deletes a doctor only when they have no appointment history.</summary>
    Task<ServiceResult> DeleteAsync(int doctorId);
}
