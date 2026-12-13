using HospitalManagementSystem.Data;
using HospitalManagementSystem.Models;
using HospitalManagementSystem.Services;
using Microsoft.EntityFrameworkCore;
using System.Linq.Expressions;

namespace HospitalManagementSystem.Repositories;

public class PaymentRepository : BaseRepository<Payment>, IPaymentRepository
{
    public PaymentRepository(HmsDbContext context) : base(context)
    {
    }

    public async Task<IReadOnlyList<PaymentListItem>> ListForBillAsync(int billId)
        => await Set.AsNoTracking()
                   .Where(p => p.BillId == billId)
                   .OrderByDescending(p => p.PaymentDate)
                   .ThenByDescending(p => p.PaymentId)
                   .Select(Project)
                   .ToListAsync();

    public async Task<decimal> SumForBillAsync(int billId)
    {
        // Nullable projection -> SQL SUM returns NULL for bills without
        // payments, which ?? turns back into 0.
        var sum = await Context.Payments
            .Where(p => p.BillId == billId)
            .SumAsync(p => (decimal?)p.AmountPaid);

        return sum ?? 0m;
    }

    /// <summary>Ordering must happen BEFORE the projection (EF Core rule).</summary>
    private static Expression<Func<Payment, PaymentListItem>> Project = p =>
        new PaymentListItem(
            p.PaymentId,
            p.BillId,
            p.PaymentDate,
            p.AmountPaid,
            p.PaymentMethod,
            p.ReferenceNumber);
}
