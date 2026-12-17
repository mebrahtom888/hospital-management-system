namespace HospitalManagementSystem.Utilities;

/// <summary>
/// Central Admin/Staff authorization rules. The UI hides or disables what
/// Staff cannot do, but every service also checks here, so the rules hold
/// no matter how a service is called.
///
/// Matrix (approved):
///   Admin - everything, including master data (doctors, departments),
///           patient deletion and user management.
///   Staff  - daily operations: patients (add/edit), appointments,
///           admissions, billing, reports, own password.
/// </summary>
public static class Permissions
{
    public static bool IsAdmin => SessionManager.IsAdmin;

    /// <summary>Doctors and departments are master data: Admin only.</summary>
    public static bool CanManageMasterData => IsAdmin;

    /// <summary>Patient records are only removed by Admins (and only when
    /// they have no medical/billing history).</summary>
    public static bool CanDeletePatients => IsAdmin;

    /// <summary>Creating, disabling and resetting user accounts.</summary>
    public static bool CanManageUsers => IsAdmin;

    /// <summary>Voiding/reversing recorded payments.</summary>
    public static bool CanVoidPayments => IsAdmin;

    public static string AdminOnly(string action)
        => $"Only administrators can {action}.";
}
