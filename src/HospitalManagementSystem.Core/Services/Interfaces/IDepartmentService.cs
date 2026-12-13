using HospitalManagementSystem.Models;
using HospitalManagementSystem.Utilities;

namespace HospitalManagementSystem.Services;

/// <summary>
/// Business logic for hospital departments (the dropdown source for doctors
/// and, later, appointments).
/// </summary>
public interface IDepartmentService
{
    /// <summary>All departments with their doctor count, ordered by name.</summary>
    Task<IReadOnlyList<DepartmentListItem>> GetAllAsync();

    /// <summary>Search by department name or location; empty text returns everything.</summary>
    Task<IReadOnlyList<DepartmentListItem>> SearchAsync(string? term);

    Task<ServiceResult<Department>> SaveAsync(Department department, bool isNew);

    /// <summary>Deletes a department, but only when no doctors are assigned to it.</summary>
    Task<ServiceResult> DeleteAsync(int departmentId);
}
