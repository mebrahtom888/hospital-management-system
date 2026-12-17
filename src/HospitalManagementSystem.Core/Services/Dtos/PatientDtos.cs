namespace HospitalManagementSystem.Services;

/// <summary>
/// Rich 360-degree summary for a selected patient: recent appointments,
/// admissions, bills, and financial totals.
/// </summary>
public record PatientSummaryDto(
    int PatientId,
    int TotalAppointments,
    int ScheduledAppointments,
    int TotalAdmissions,
    bool HasActiveAdmission,
    string? ActiveWardRoom,
    int TotalBills,
    decimal TotalBilled,
    decimal TotalPaid,
    decimal OutstandingBalance,
    IReadOnlyList<PatientAppointmentDto> RecentAppointments,
    IReadOnlyList<PatientAdmissionDto> RecentAdmissions,
    IReadOnlyList<PatientBillDto> RecentBills);

public record PatientAppointmentDto(
    int AppointmentId,
    DateTime AppointmentDateTime,
    string DoctorName,
    string Status,
    string? Notes);

public record PatientAdmissionDto(
    int AdmissionId,
    DateTime AdmissionDate,
    DateTime? DischargeDate,
    string Ward,
    string RoomNumber,
    string Status);

public record PatientBillDto(
    int BillId,
    DateTime BillDate,
    string ServiceDescription,
    decimal TotalAmount,
    decimal PaidAmount,
    decimal OutstandingBalance,
    string Status);
