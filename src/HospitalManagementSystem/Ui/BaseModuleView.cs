namespace HospitalManagementSystem.Ui;

/// <summary>
/// Common base class for all module views hosted inside the main window.
/// </summary>
public abstract class BaseModuleView : UserControl, IModuleView
{
    public event Action<NavigationRequest>? NavigationRequested;

    public abstract string Title { get; }
    public virtual string Subtitle => string.Empty;
    public virtual bool HasUnsavedChanges => false;

    protected BaseModuleView()
    {
        Dock = DockStyle.Fill;
        BackColor = HospitalManagementSystem.Utilities.AppTheme.Background;
        Font = UiHelper.BodyFont;
    }

    public virtual Task OnActivatedAsync(NavigationRequest? request = null)
        => Task.CompletedTask;

    public virtual void HandleShortcut(Keys keyData)
    {
    }

    protected void NavigateTo(
        AppSection section,
        int? patientId = null,
        string? prefillDescription = null,
        bool openCreateModal = false)
        => NavigationRequested?.Invoke(new NavigationRequest(section, patientId, prefillDescription, openCreateModal));

    protected void ShowUnexpected(Exception ex)
        => UiHelper.ShowUnexpectedError(FindForm(), $"UI ({GetType().Name})", ex);

    protected Task RunBusyAsync(Func<Task> action, params Control[] controlsToLock)
        => UiHelper.RunBusyAsync(this, action, controlsToLock);
}
