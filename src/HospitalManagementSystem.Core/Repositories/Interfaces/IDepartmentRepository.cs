using HospitalManagementSystem.Models;

namespace HospitalManagementSystem.Repositories;

/// <summary>
/// Department data access. <see cref="ListAsync"/> returns departments
/// ordered by name (used by every dropdown in the application).
/// </summary>
public interface IDepartmentRepository : IRepository<Department>
{
}
