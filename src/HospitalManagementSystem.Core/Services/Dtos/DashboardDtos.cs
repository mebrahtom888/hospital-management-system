namespace HospitalManagementSystem.Services;

/// <summary>Summary counters shown on the dashboard cards.</summary>
public record DashboardStats(
    int TotalPatients,
    int TotalDoctors,
    int TotalAppointments,
    int CurrentAdmissions);

/// <summary>Operational & financial KPIs for the enhanced dashboard.</summary>
public record ExtendedDashboardStats(
    int TotalPatients,
    int TotalDoctors,
    int TotalAppointments,
    int TodayAppointments,
    int TodayScheduledAppointments,
    int CurrentAdmissions,
    int OpenBillsCount,
    decimal TotalOutstandingBalance,
    decimal CollectedToday);

/// <summary>One row of the "Recent appointments" grid.</summary>
public record RecentAppointmentDto(
    DateTime AppointmentDateTime,
    string PatientName,
    string DoctorName,
    string Status);

/// <summary>One row of the "Recent payments" grid.</summary>
public record RecentPaymentDto(
    DateTime PaymentDate,
    string PatientName,
    string ServiceDescription,
    decimal AmountPaid,
    string PaymentMethod);
