namespace HospitalManagementSystem.Services;

/// <summary>
/// Flat row shown in the bills grid. Paid/balance are computed in SQL from
/// the bill's payments; <see cref="Status"/> is stored and kept in sync by
/// <see cref="IBillService"/>.
/// </summary>
public record BillListItem(
    int BillId,
    int PatientId,
    string PatientName,
    string ServiceDescription,
    decimal TotalAmount,
    DateTime BillDate,
    string Status,
    decimal PaidAmount,
    decimal OutstandingBalance);

/// <summary>Flat row shown in the payments grid of the selected bill.</summary>
public record PaymentListItem(
    int PaymentId,
    int BillId,
    DateTime PaymentDate,
    decimal AmountPaid,
    string PaymentMethod,
    string? ReferenceNumber);

/// <summary>Complete receipt snapshot for printing/exporting a bill and its payments.</summary>
public record BillReceiptDto(
    int BillId,
    string PatientName,
    string PatientPhone,
    string ServiceDescription,
    DateTime BillDate,
    decimal TotalAmount,
    decimal PaidAmount,
    decimal OutstandingBalance,
    string Status,
    IReadOnlyList<PaymentListItem> Payments);
