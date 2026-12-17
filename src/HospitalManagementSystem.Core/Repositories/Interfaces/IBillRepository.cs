using HospitalManagementSystem.Models;
using HospitalManagementSystem.Services;

namespace HospitalManagementSystem.Repositories;

public interface IBillRepository : IRepository<Bill>
{
    /// <summary>Bills with patient name, paid amount and balance (newest first).</summary>
    Task<IReadOnlyList<BillListItem>> ListWithNamesAsync();

    /// <summary>Search by patient name, service description or status.</summary>
    Task<IReadOnlyList<BillListItem>> SearchWithNamesAsync(string term);

    Task<bool> PatientExistsAsync(int patientId);

    /// <summary>Number of payments on a bill - protects deletes.</summary>
    Task<int> CountPaymentsAsync(int billId);

    /// <summary>Builds a complete receipt snapshot for one bill, or null when missing.</summary>
    Task<BillReceiptDto?> GetReceiptAsync(int billId);
}
