namespace HospitalManagementSystem.Ui;

public enum AppSection
{
    Dashboard,
    Patients,
    Doctors,
    Departments,
    Appointments,
    Admissions,
    Billing,
    Reports,
    Users
}

/// <summary>
/// Optional context passed when navigating between modules (for example,
/// jumping from a completed appointment or discharged admission to Billing).
/// </summary>
public sealed record NavigationRequest(
    AppSection Section,
    int? PatientId = null,
    string? PrefillDescription = null,
    bool OpenCreateModal = false);

/// <summary>
/// Contract implemented by every module view hosted inside the main shell.
/// </summary>
public interface IModuleView
{
    string Title { get; }
    string Subtitle { get; }
    bool HasUnsavedChanges { get; }

    Task OnActivatedAsync(NavigationRequest? request = null);
    void HandleShortcut(Keys keyData);
}
