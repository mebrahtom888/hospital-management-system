using HospitalManagementSystem.Data;
using HospitalManagementSystem.Models;
using Microsoft.EntityFrameworkCore;

namespace HospitalManagementSystem.Repositories;

public class DepartmentRepository : BaseRepository<Department>, IDepartmentRepository
{
    public DepartmentRepository(HmsDbContext context) : base(context)
    {
    }

    public override async Task<IReadOnlyList<Department>> ListAsync()
        => await Set.AsNoTracking()
                    .OrderBy(d => d.Name)
                    .ToListAsync();

    public async Task<IReadOnlyList<Department>> SearchAsync(string term)
        => await Set.AsNoTracking()
                    .Where(d => d.Name.Contains(term)
                                || (d.Location ?? string.Empty).Contains(term))
                    .OrderBy(d => d.Name)
                    .ToListAsync();

    public async Task<IReadOnlyDictionary<int, int>> GetDoctorCountsAsync()
        => await Context.Doctors
                        .GroupBy(d => d.DepartmentId)
                        .ToDictionaryAsync(g => g.Key, g => g.Count());

    public async Task<bool> NameExistsAsync(string name, int excludeDepartmentId = 0)
    {
        var normalized = name.Trim().ToLower();
        return await Set.AnyAsync(d => d.Name.ToLower() == normalized
                                       && d.DepartmentId != excludeDepartmentId);
    }
}
