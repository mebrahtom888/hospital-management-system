using HospitalManagementSystem.Data;
using HospitalManagementSystem.Models;
using Microsoft.EntityFrameworkCore;

namespace HospitalManagementSystem.Repositories;

public class PatientRepository : BaseRepository<Patient>, IPatientRepository
{
    public PatientRepository(HmsDbContext context) : base(context)
    {
    }

    /// <summary>Grid list, always ordered by patient name.</summary>
    public override async Task<IReadOnlyList<Patient>> ListAsync()
        => await Set.AsNoTracking()
                    .OrderBy(p => p.FullName)
                    .ToListAsync();

    public async Task<IReadOnlyList<Patient>> SearchAsync(string term)
    {
        var query = Set.AsNoTracking();

        if (int.TryParse(term, out var id))
        {
            // A numeric term can match the ID or appear inside name/phone.
            query = query.Where(p => p.PatientId == id
                                     || p.FullName.Contains(term)
                                     || p.PhoneNumber.Contains(term));
        }
        else
        {
            query = query.Where(p => p.FullName.Contains(term)
                                     || p.PhoneNumber.Contains(term));
        }

        return await query.OrderBy(p => p.FullName).ToListAsync();
    }

    public async Task<PatientRelations> GetRelationsAsync(int patientId)
    {
        var appointments = await Context.Appointments.CountAsync(a => a.PatientId == patientId);
        var admissions = await Context.Admissions.CountAsync(a => a.PatientId == patientId);
        var bills = await Context.Bills.CountAsync(b => b.PatientId == patientId);

        return new PatientRelations(appointments, admissions, bills);
    }
}
