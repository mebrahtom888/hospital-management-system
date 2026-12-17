namespace HospitalManagementSystem.Services;

/// <summary>
/// Provides the summary figures and recent activity for the main dashboard.
/// </summary>
public interface IDashboardService
{
    Task<DashboardStats> GetStatsAsync();

    /// <summary>Extended operational &amp; financial KPIs for the dashboard.</summary>
    Task<ExtendedDashboardStats> GetExtendedStatsAsync();

    /// <summary>The most recent appointments (patient and doctor names included).</summary>
    Task<IReadOnlyList<RecentAppointmentDto>> GetRecentAppointmentsAsync(int limit = 8);

    /// <summary>Today's appointments ordered chronologically.</summary>
    Task<IReadOnlyList<RecentAppointmentDto>> GetTodayAppointmentsAsync(int limit = 12);

    /// <summary>The most recent payments (patient and service included).</summary>
    Task<IReadOnlyList<RecentPaymentDto>> GetRecentPaymentsAsync(int limit = 8);
}
