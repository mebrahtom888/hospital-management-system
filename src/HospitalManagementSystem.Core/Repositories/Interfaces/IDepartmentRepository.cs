using HospitalManagementSystem.Models;

namespace HospitalManagementSystem.Repositories;

/// <summary>
/// Department data access. <see cref="ListAsync"/> returns departments
/// ordered by name (used by every dropdown in the application).
/// </summary>
public interface IDepartmentRepository : IRepository<Department>
{
    /// <summary>Search by department name or location.</summary>
    Task<IReadOnlyList<Department>> SearchAsync(string term);

    /// <summary>Doctor count per department id - used by the grid and delete guard.</summary>
    Task<IReadOnlyDictionary<int, int>> GetDoctorCountsAsync();

    /// <summary>True when another department already uses this name (case-insensitive).</summary>
    Task<bool> NameExistsAsync(string name, int excludeDepartmentId = 0);
}
