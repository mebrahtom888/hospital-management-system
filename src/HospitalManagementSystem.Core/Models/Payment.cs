namespace HospitalManagementSystem.Models;

/// <summary>
/// A payment made against a bill. Multiple payments can settle one bill.
/// </summary>
public class Payment
{
    public const string MethodCash = "Cash";
    public const string MethodCard = "Card";
    public const string MethodBankTransfer = "BankTransfer";

    public int PaymentId { get; set; }

    public int BillId { get; set; }
    public Bill Bill { get; set; } = null!;

    public decimal AmountPaid { get; set; }
    public DateTime PaymentDate { get; set; } = DateTime.UtcNow;
    public string PaymentMethod { get; set; } = MethodCash;
    public string? ReferenceNumber { get; set; }
}
