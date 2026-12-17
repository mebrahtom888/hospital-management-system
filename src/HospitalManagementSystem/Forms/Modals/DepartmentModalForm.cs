using HospitalManagementSystem.Models;
using HospitalManagementSystem.Services;
using HospitalManagementSystem.Ui;

namespace HospitalManagementSystem.Forms.Modals;

/// <summary>
/// Modal dialog for adding or editing a hospital department.
/// </summary>
public sealed class DepartmentModalForm : BaseModalForm
{
    private readonly IDepartmentService _service;
    private readonly DepartmentListItem? _existing;

    private readonly TextBox _txtName = UiHelper.CreateTextBox(100, placeholder: "e.g. Cardiology");
    private readonly TextBox _txtLocation = UiHelper.CreateTextBox(100, placeholder: "e.g. Building A, Floor 2");
    private readonly TextBox _txtDescription = UiHelper.CreateMultilineTextBox(250, 72);

    public DepartmentModalForm(IDepartmentService service, DepartmentListItem? existing = null)
        : base(existing is null ? "Add Department" : $"Edit Department #{existing.DepartmentId}", "Save")
    {
        _service = service;
        _existing = existing;

        AddField("Department Name *", _txtName);
        AddField("Location", _txtLocation);
        AddField("Description", _txtDescription);

        if (existing is not null)
        {
            _txtName.Text = existing.Name;
            _txtLocation.Text = existing.Location ?? string.Empty;
            _txtDescription.Text = existing.Description ?? string.Empty;
        }

        FinalizeLayout();
    }

    protected override async Task<bool> OnSubmitAsync()
    {
        var isNew = _existing is null;
        var department = new Department
        {
            DepartmentId = _existing?.DepartmentId ?? 0,
            Name = _txtName.Text,
            Location = _txtLocation.Text,
            Description = _txtDescription.Text
        };

        var result = await _service.SaveAsync(department, isNew);
        if (!result.Success)
        {
            ShowValidationError(result.ErrorMessage);
            return false;
        }

        return true;
    }
}
