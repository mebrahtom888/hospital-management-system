using HospitalManagementSystem.Data;
using HospitalManagementSystem.Models;
using Microsoft.EntityFrameworkCore;

namespace HospitalManagementSystem.Repositories;

public class DoctorRepository : BaseRepository<Doctor>, IDoctorRepository
{
    public DoctorRepository(HmsDbContext context) : base(context)
    {
    }

    public async Task<IReadOnlyList<Doctor>> ListWithDepartmentAsync()
        => await Set.AsNoTracking()
                    .Include(d => d.Department)
                    .OrderBy(d => d.FullName)
                    .ToListAsync();

    public async Task<IReadOnlyList<Doctor>> SearchWithDepartmentAsync(string term)
    {
        var query = Set.AsNoTracking()
            .Include(d => d.Department)
            .Where(d => d.FullName.Contains(term)
                        || d.Specialization.Contains(term)
                        || d.PhoneNumber.Contains(term)
                        || d.Email.Contains(term)
                        || d.Department!.Name.Contains(term));

        return await query.OrderBy(d => d.FullName).ToListAsync();
    }

    public async Task<int> GetAppointmentsCountAsync(int doctorId)
        => await Context.Appointments.CountAsync(a => a.DoctorId == doctorId);

    public async Task<bool> EmailExistsAsync(string email, int excludeDoctorId = 0)
    {
        var normalized = email.Trim().ToLower();
        return await Set.AnyAsync(d => d.Email.ToLower() == normalized
                                       && d.DoctorId != excludeDoctorId);
    }
}
