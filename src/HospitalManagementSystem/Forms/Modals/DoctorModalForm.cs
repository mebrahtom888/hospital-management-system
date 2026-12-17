using HospitalManagementSystem.Models;
using HospitalManagementSystem.Services;
using HospitalManagementSystem.Ui;

namespace HospitalManagementSystem.Forms.Modals;

/// <summary>
/// Modal dialog for adding or editing a doctor record.
/// </summary>
public sealed class DoctorModalForm : BaseModalForm
{
    private readonly IDoctorService _service;
    private readonly DoctorListItem? _existing;

    private readonly TextBox _txtName = UiHelper.CreateTextBox(100, placeholder: "e.g. Dr. Jane Doe");
    private readonly TextBox _txtSpecialization = UiHelper.CreateTextBox(100, placeholder: "e.g. Cardiology");
    private readonly TextBox _txtPhone = UiHelper.CreateTextBox(20, placeholder: "e.g. +1-555-0140");
    private readonly TextBox _txtEmail = UiHelper.CreateTextBox(100, placeholder: "doctor@hospital.org");
    private readonly ComboBox _cboDepartment = UiHelper.CreateComboBox();

    public DoctorModalForm(
        IDoctorService service,
        IReadOnlyList<Department> departments,
        DoctorListItem? existing = null)
        : base(existing is null ? "Add Doctor" : $"Edit Doctor #{existing.DoctorId}", "Save")
    {
        _service = service;
        _existing = existing;

        _cboDepartment.DisplayMember = nameof(Department.Name);
        _cboDepartment.ValueMember = nameof(Department.DepartmentId);
        _cboDepartment.DataSource = departments.ToList();

        AddField("Full Name *", _txtName);
        AddField("Specialization *", _txtSpecialization);
        AddField("Phone Number *", _txtPhone);
        AddField("E-mail *", _txtEmail);
        AddField("Department *", _cboDepartment);

        if (existing is not null)
        {
            _txtName.Text = existing.FullName;
            _txtSpecialization.Text = existing.Specialization;
            _txtPhone.Text = existing.PhoneNumber;
            _txtEmail.Text = existing.Email;
            _cboDepartment.SelectedValue = existing.DepartmentId;
        }
        else
        {
            _cboDepartment.SelectedIndex = -1;
        }

        FinalizeLayout();
    }

    protected override async Task<bool> OnSubmitAsync()
    {
        var isNew = _existing is null;
        var doctor = new Doctor
        {
            DoctorId = _existing?.DoctorId ?? 0,
            FullName = _txtName.Text,
            Specialization = _txtSpecialization.Text,
            PhoneNumber = _txtPhone.Text,
            Email = _txtEmail.Text,
            DepartmentId = _cboDepartment.SelectedValue is int id ? id : 0
        };

        var result = await _service.SaveAsync(doctor, isNew);
        if (!result.Success)
        {
            ShowValidationError(result.ErrorMessage);
            return false;
        }

        return true;
    }
}
