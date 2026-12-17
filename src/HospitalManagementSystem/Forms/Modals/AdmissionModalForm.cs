using HospitalManagementSystem.Models;
using HospitalManagementSystem.Services;
using HospitalManagementSystem.Ui;

namespace HospitalManagementSystem.Forms.Modals;

/// <summary>
/// Modal dialog for admitting a patient or editing/viewing an admission stay.
/// </summary>
public sealed class AdmissionModalForm : BaseModalForm
{
    private readonly IAdmissionService _service;
    private readonly AdmissionListItem? _existing;

    private readonly ComboBox _cboPatient = UiHelper.CreateComboBox();
    private readonly DateTimePicker _dtpAdmission = UiHelper.CreateDatePicker();
    private readonly TextBox _txtWard = UiHelper.CreateTextBox(50, placeholder: "e.g. General, ICU, Maternity");
    private readonly TextBox _txtRoom = UiHelper.CreateTextBox(20, placeholder: "e.g. 204-A");
    private readonly TextBox _txtNotes = UiHelper.CreateMultilineTextBox(500, 60);

    public AdmissionModalForm(
        IAdmissionService service,
        IReadOnlyList<SelectionOption> patients,
        AdmissionListItem? existing = null,
        int? prefillPatientId = null)
        : base(
            existing is null
                ? "Admit Patient"
                : !existing.IsActive
                    ? $"Admission #{existing.AdmissionId} (Discharged)"
                    : $"Edit Admission #{existing.AdmissionId}",
            "Save",
            readOnly: existing is not null && !existing.IsActive)
    {
        _service = service;
        _existing = existing;

        _cboPatient.DisplayMember = nameof(SelectionOption.Name);
        _cboPatient.ValueMember = nameof(SelectionOption.Id);
        _cboPatient.DataSource = patients.ToList();

        _dtpAdmission.MinDate = new DateTime(1900, 1, 1);
        _dtpAdmission.MaxDate = new DateTime(2100, 12, 31);

        AddField("Patient *", _cboPatient);
        AddField("Admission Date *", _dtpAdmission);
        AddField("Ward *", _txtWard);
        AddField("Room Number *", _txtRoom);
        AddField("Notes", _txtNotes);

        if (existing is not null)
        {
            _cboPatient.SelectedValue = existing.PatientId;
            _dtpAdmission.Value = existing.AdmissionDate.Date;
            _txtWard.Text = existing.Ward;
            _txtRoom.Text = existing.RoomNumber;
            _txtNotes.Text = existing.Notes ?? string.Empty;

            if (!existing.IsActive)
            {
                _cboPatient.Enabled = false;
                _dtpAdmission.Enabled = false;
                _txtWard.ReadOnly = true;
                _txtRoom.ReadOnly = true;
                _txtNotes.ReadOnly = true;
            }
        }
        else
        {
            _cboPatient.SelectedIndex = -1;
            if (prefillPatientId is int pid)
            {
                _cboPatient.SelectedValue = pid;
            }
            _dtpAdmission.Value = DateTime.Today;
        }

        FinalizeLayout();
    }

    protected override async Task<bool> OnSubmitAsync()
    {
        var isNew = _existing is null;
        var admissionDate = _existing is not null
            ? _dtpAdmission.Value.Date + _existing.AdmissionDate.TimeOfDay
            : _dtpAdmission.Value.Date + DateTime.Now.TimeOfDay;

        var admission = new Admission
        {
            AdmissionId = _existing?.AdmissionId ?? 0,
            PatientId = _cboPatient.SelectedValue is int patientId ? patientId : 0,
            AdmissionDate = admissionDate,
            DischargeDate = null,
            Ward = _txtWard.Text,
            RoomNumber = _txtRoom.Text,
            Notes = _txtNotes.Text
        };

        var result = await _service.SaveAsync(admission, isNew);
        if (!result.Success)
        {
            ShowValidationError(result.ErrorMessage);
            return false;
        }

        return true;
    }
}
