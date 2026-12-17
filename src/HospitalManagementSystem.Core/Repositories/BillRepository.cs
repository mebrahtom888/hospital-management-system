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

    public async Task<BillReceiptDto?> GetReceiptAsync(int billId)
    {
        var bill = await Set.AsNoTracking()
            .Where(b => b.BillId == billId)
            .Select(b => new
            {
                b.BillId,
                PatientName = b.Patient.FullName,
                PatientPhone = b.Patient.PhoneNumber,
                b.ServiceDescription,
                b.BillDate,
                b.TotalAmount,
                b.Status
            })
            .FirstOrDefaultAsync();

        if (bill is null)
        {
            return null;
        }

        var payments = await Context.Payments.AsNoTracking()
            .Where(p => p.BillId == billId)
            .OrderByDescending(p => p.PaymentDate)
            .ThenByDescending(p => p.PaymentId)
            .Select(p => new PaymentListItem(
                p.PaymentId,
                p.BillId,
                p.PaymentDate,
                p.AmountPaid,
                p.PaymentMethod,
                p.ReferenceNumber))
            .ToListAsync();

        var paid = payments.Sum(p => p.AmountPaid);

        return new BillReceiptDto(
            bill.BillId,
            bill.PatientName,
            bill.PatientPhone,
            bill.ServiceDescription,
            bill.BillDate,
            bill.TotalAmount,
            paid,
            bill.TotalAmount - paid,
            bill.Status,
            payments);
    }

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
