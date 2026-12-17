using HospitalManagementSystem.Models;

namespace HospitalManagementSystem.Repositories;

public interface IDoctorRepository : IRepository<Doctor>
{
    /// <summary>All doctors with their department loaded (for grids).</summary>
    Task<IReadOnlyList<Doctor>> ListWithDepartmentAsync();

    /// <summary>Search by name, specialization, phone, email or department name.</summary>
    Task<IReadOnlyList<Doctor>> SearchWithDepartmentAsync(string term);

    /// <summary>Number of appointments - used to protect deletions.</summary>
    Task<int> GetAppointmentsCountAsync(int doctorId);

    /// <summary>True when another doctor already uses this e-mail (case-insensitive).</summary>
    Task<bool> EmailExistsAsync(string email, int excludeDoctorId = 0);
}
