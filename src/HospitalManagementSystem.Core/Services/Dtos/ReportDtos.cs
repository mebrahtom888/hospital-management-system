namespace HospitalManagementSystem.Services;

/// <summary>One row of the "Appointments by Status" report.</summary>
public record StatusCountRow(string Status, int Count);

/// <summary>One row of the "Doctor Workload" report.</summary>
public record DoctorWorkloadRow(
    string DoctorName,
    string DepartmentName,
    int Total,
    int Scheduled,
    int Completed,
    int Cancelled);

/// <summary>One row of the "Department Summary" report.</summary>
public record DepartmentSummaryRow(
    string DepartmentName,
    string Location,
    int Doctors,
    int Appointments);

/// <summary>One row of the "Billing & Revenue" report (per payment method).</summary>
public record RevenueRow(string PaymentMethod, int Payments, decimal TotalPaid);

/// <summary>KPI cards shown above every report.</summary>
public record ReportSummary(
    int TotalPatients,
    int TotalDoctors,
    int AppointmentsInPeriod,
    decimal BilledInPeriod,
    decimal CollectedInPeriod,
    decimal OutstandingTotal);
