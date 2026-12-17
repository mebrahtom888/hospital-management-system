namespace HospitalManagementSystem.Services;

/// <summary>
/// Read-only analytics for the Reports screen. All queries are aggregates
/// executed in SQL; nothing here writes to the database.
/// The period is inclusive on both dates (from 00:00 of <c>from</c> up to
/// but not including 00:00 of the day after <c>to</c>).
/// </summary>
public interface IReportService
{
    /// <summary>Appointment counts grouped by status inside the period.</summary>
    Task<IReadOnlyList<StatusCountRow>> GetAppointmentStatusReportAsync(DateTime from, DateTime to);

    /// <summary>Appointments per doctor (by status) inside the period.</summary>
    Task<IReadOnlyList<DoctorWorkloadRow>> GetDoctorWorkloadReportAsync(DateTime from, DateTime to);

    /// <summary>Doctors and appointments per department inside the period.</summary>
    Task<IReadOnlyList<DepartmentSummaryRow>> GetDepartmentReportAsync(DateTime from, DateTime to);

    /// <summary>Collected money grouped by payment method inside the period.</summary>
    Task<IReadOnlyList<RevenueRow>> GetRevenueReportAsync(DateTime from, DateTime to);

    /// <summary>Ward-level admissions, active occupancy and average length of stay.</summary>
    Task<IReadOnlyList<AdmissionSummaryRow>> GetAdmissionReportAsync(DateTime from, DateTime to);

    /// <summary>All open Unpaid and Partial bills ordered by highest outstanding balance.</summary>
    Task<IReadOnlyList<OutstandingBillRow>> GetOutstandingBillsReportAsync();

    /// <summary>KPI totals for the cards (period + all-time figures).</summary>
    Task<ReportSummary> GetSummaryAsync(DateTime from, DateTime to);
}
