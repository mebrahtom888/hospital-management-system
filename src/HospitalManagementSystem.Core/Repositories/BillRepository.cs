using HospitalManagementSystem.Data;
using HospitalManagementSystem.Models;
using HospitalManagementSystem.Services;
using Microsoft.EntityFrameworkCore;
using System.Linq.Expressions;

namespace HospitalManagementSystem.Repositories;

public class BillRepository : BaseRepository<Bill>, IBillRepository
{
    public BillRepository(HmsDbContext context) : base(context)
    {
    }

    public async Task<IReadOnlyList<BillListItem>> ListWithNamesAsync()
        => await Set.AsNoTracking()
                   .OrderByDescending(b => b.BillDate)
                   .Select(Project)
                   .ToListAsync();

    public async Task<IReadOnlyList<BillListItem>> SearchWithNamesAsync(string term)
        => await Set.AsNoTracking()
                   .Where(b => b.Patient.FullName.Contains(term)
                               || b.ServiceDescription.Contains(term)
                               || b.Status.Contains(term))
                   .OrderByDescending(b => b.BillDate)
                   .Select(Project)
                   .ToListAsync();

    public Task<bool> PatientExistsAsync(int patientId)
        => Context.Patients.AnyAsync(p => p.PatientId == patientId);

    public async Task<int> CountPaymentsAsync(int billId)
        => await Context.Payments.CountAsync(p => p.BillId == billId);

    /// <summary>
    /// Ordering must happen BEFORE the projection: EF Core cannot translate
    /// OrderBy over a constructor call. Payment sums become correlated
    /// aggregates in SQL (COALESCE to 0 for bills without payments).
    /// </summary>
    private static Expression<Func<Bill, BillListItem>> Project = b =>
        new BillListItem(
            b.BillId,
            b.PatientId,
            b.Patient.FullName,
            b.ServiceDescription,
            b.TotalAmount,
            b.BillDate,
            b.Status,
            b.Payments.Sum(p => p.AmountPaid),
            b.TotalAmount - b.Payments.Sum(p => p.AmountPaid));
}
