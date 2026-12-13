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
}
