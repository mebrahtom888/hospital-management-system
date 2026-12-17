using HospitalManagementSystem.Models;
using HospitalManagementSystem.Services;
using HospitalManagementSystem.Ui;
using HospitalManagementSystem.Utilities;

namespace HospitalManagementSystem.Forms.Modals;

/// <summary>
/// Modal dialog for registering or editing a patient record.
/// </summary>
public sealed class PatientModalForm : BaseModalForm
{
    private readonly IPatientService _service;
    private readonly Patient? _existing;

    private readonly TextBox _txtName = UiHelper.CreateTextBox(100, placeholder: "Full legal name");
    private readonly ComboBox _cboGender = UiHelper.CreateComboBox();
    private readonly DateTimePicker _dtpDob = UiHelper.CreateDatePicker();
    private readonly Label _lblAge = new();
    private readonly TextBox _txtPhone = UiHelper.CreateTextBox(20, placeholder: "e.g. +1-555-0100");
    private readonly TextBox _txtAddress = UiHelper.CreateMultilineTextBox(250, 60);

    public int? SavedPatientId { get; private set; }

    public PatientModalForm(IPatientService service, Patient? existing = null)
        : base(existing is null ? "Register Patient" : $"Edit Patient #{existing.PatientId}", "Save")
    {
        _service = service;
        _existing = existing;

        _cboGender.Items.AddRange([Patient.GenderMale, Patient.GenderFemale, Patient.GenderOther]);
        _dtpDob.MinDate = new DateTime(1900, 1, 1);
        _dtpDob.MaxDate = DateTime.Today;
        _dtpDob.Value = new DateTime(1990, 1, 1);
        _dtpDob.ValueChanged += (_, _) => UpdateAgeLabel();

        _lblAge.AutoSize = true;
        _lblAge.Font = UiHelper.SmallFont;
        _lblAge.ForeColor = AppTheme.TextMuted;
        _lblAge.Margin = new Padding(0, 2, 0, 2);

        AddField("Full Name *", _txtName);
        AddField("Gender *", _cboGender);
        AddField("Date of Birth *", _dtpDob);
        AddControlRow(_lblAge);
        AddField("Phone Number *", _txtPhone);
        AddField("Address *", _txtAddress);

        if (existing is not null)
        {
            _txtName.Text = existing.FullName;
            _cboGender.SelectedItem = existing.Gender;
            _dtpDob.Value = existing.DateOfBirth.Date;
            _txtPhone.Text = existing.PhoneNumber;
            _txtAddress.Text = existing.Address;
        }
        else
        {
            _cboGender.SelectedIndex = -1;
        }

        UpdateAgeLabel();
        FinalizeLayout();
    }

    protected override async Task<bool> OnSubmitAsync()
    {
        var isNew = _existing is null;
        var patient = new Patient
        {
            PatientId = _existing?.PatientId ?? 0,
            FullName = _txtName.Text,
            Gender = _cboGender.SelectedItem?.ToString() ?? string.Empty,
            DateOfBirth = _dtpDob.Value.Date,
            Address = _txtAddress.Text,
            PhoneNumber = _txtPhone.Text
        };

        if (isNew && !string.IsNullOrWhiteSpace(patient.FullName) && !string.IsNullOrWhiteSpace(patient.PhoneNumber))
        {
            var dupes = await _service.FindPotentialDuplicatesAsync(
                patient.FullName, patient.DateOfBirth, patient.PhoneNumber);
            if (dupes.Count > 0)
            {
                var names = string.Join("\n", dupes.Take(3)
                    .Select(d => $"  • #{d.PatientId} {d.FullName} ({d.PhoneNumber}, DOB {d.DateOfBirth:yyyy-MM-dd})"));
                var proceed = MessageBox.Show(this,
                    $"A patient with a matching phone number or name + date of birth already exists:\n\n{names}\n\nRegister as a new patient anyway?",
                    "Possible Duplicate Patient",
                    MessageBoxButtons.YesNo,
                    MessageBoxIcon.Warning);
                if (proceed != DialogResult.Yes) return false;
            }
        }

        var result = await _service.SaveAsync(patient, isNew);
        if (!result.Success)
        {
            ShowValidationError(result.ErrorMessage);
            return false;
        }

        SavedPatientId = result.Data?.PatientId ?? _existing?.PatientId;
        return true;
    }

    private void UpdateAgeLabel()
    {
        var age = CalculateAge(_dtpDob.Value.Date, DateTime.Today);
        _lblAge.Text = $"Age: {age} year(s)";
    }

    private static int CalculateAge(DateTime dob, DateTime today)
    {
        var age = today.Year - dob.Year;
        if (dob.Date > today.AddYears(-age)) age--;
        return Math.Max(0, age);
    }
}
