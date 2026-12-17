using HospitalManagementSystem.Models;
using HospitalManagementSystem.Utilities;

namespace HospitalManagementSystem.Services;

/// <summary>
/// Business logic for bills and their payments. Rules:
/// bill status is always DERIVED from payments (>= total -> Paid,
/// partial -> Partial, none -> Unpaid), a payment can never exceed the
/// outstanding balance, and bills with payment history cannot be deleted.
/// </summary>
public interface IBillService
{
    /// <summary>All bills with paid amount and balance, newest first.</summary>
    Task<IReadOnlyList<BillListItem>> GetAllAsync();

    /// <summary>Search by patient name, service description or status.</summary>
    Task<IReadOnlyList<BillListItem>> SearchAsync(string? term);

    /// <summary>Patients for the selection dropdown (ordered by name).</summary>
    Task<IReadOnlyList<SelectionOption>> GetPatientsAsync();

    /// <summary>Payments recorded against one bill (newest first).</summary>
    Task<IReadOnlyList<PaymentListItem>> GetPaymentsAsync(int billId);

    /// <summary>Validates and inserts (isNew) or updates a bill.</summary>
    Task<ServiceResult<Bill>> SaveAsync(Bill bill, bool isNew);

    /// <summary>Deletes a bill only when it has no payments.</summary>
    Task<ServiceResult> DeleteAsync(int billId);

    /// <summary>Records a payment and refreshes the bill's derived status.</summary>
    Task<ServiceResult<Payment>> AddPaymentAsync(Payment payment);

    /// <summary>Voids an erroneous payment (Admin only) and refreshes bill status.</summary>
    Task<ServiceResult> VoidPaymentAsync(int paymentId);

    /// <summary>Loads a printable receipt snapshot for one bill.</summary>
    Task<BillReceiptDto?> GetReceiptAsync(int billId);
}
