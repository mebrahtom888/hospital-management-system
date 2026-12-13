namespace HospitalManagementSystem.Models;

/// <summary>
/// Bill issued to a patient for hospital services.
/// One bill can have multiple payments.
/// </summary>
public class Bill
{
    public const string StatusUnpaid = "Unpaid";
    public const string StatusPartial = "Partial";
    public const string StatusPaid = "Paid";

    public int BillId { get; set; }

    public int PatientId { get; set; }
    public Patient Patient { get; set; } = null!;

    public string ServiceDescription { get; set; } = string.Empty;
    public decimal TotalAmount { get; set; }
    public DateTime BillDate { get; set; } = DateTime.UtcNow;
    public string Status { get; set; } = StatusUnpaid;

    public List<Payment> Payments { get; set; } = new();

    /// <summary>Total amount paid so far (requires Payments to be loaded).</summary>
    public decimal PaidAmount => Payments.Sum(p => p.AmountPaid);

    /// <summary>Outstanding balance (requires Payments to be loaded).</summary>
    public decimal OutstandingBalance => TotalAmount - PaidAmount;
}
