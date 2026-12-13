using HospitalManagementSystem.Models;
using HospitalManagementSystem.Services;

namespace HospitalManagementSystem.Repositories;

public interface IPaymentRepository : IRepository<Payment>
{
    /// <summary>Payments of one bill, newest first.</summary>
    Task<IReadOnlyList<PaymentListItem>> ListForBillAsync(int billId);

    /// <summary>Total amount paid on a bill (0 when there are no payments).</summary>
    Task<decimal> SumForBillAsync(int billId);
}
