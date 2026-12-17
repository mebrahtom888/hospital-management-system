using HospitalManagementSystem.Services;
using HospitalManagementSystem.Ui;
using HospitalManagementSystem.Utilities;

namespace HospitalManagementSystem.Forms.Modals;

/// <summary>
/// Modal dialog for discharging an active inpatient admission.
/// </summary>
public sealed class DischargeModalForm : BaseModalForm
{
    private readonly IAdmissionService _service;
    private readonly AdmissionListItem _admission;
    private readonly DateTimePicker _dtpDischarge = UiHelper.CreateDatePicker();

    public int StayDays { get; private set; }

    public DischargeModalForm(IAdmissionService service, AdmissionListItem admission)
        : base("Discharge Patient", "Discharge", width: 420)
    {
        _service = service;
        _admission = admission;

        var summary = new Label
        {
            Text = $"{admission.PatientName}\n{admission.Ward}, Room {admission.RoomNumber} · Admitted {admission.AdmissionDate:yyyy-MM-dd}",
            AutoSize = true,
            MaximumSize = new Size(370, 0),
            ForeColor = AppTheme.TextDark,
            BackColor = AppTheme.SurfaceAlt,
            Padding = new Padding(10, 8, 10, 8),
            Margin = new Padding(0, 2, 0, 6)
        };

        _dtpDischarge.MinDate = new DateTime(1900, 1, 1);
        _dtpDischarge.MaxDate = new DateTime(2100, 12, 31);
        _dtpDischarge.Value = DateTime.Today;

        AddControlRow(summary);
        AddField("Discharge Date *", _dtpDischarge);

        FinalizeLayout();
    }

    protected override async Task<bool> OnSubmitAsync()
    {
        var confirm = MessageBox.Show(this,
            $"Discharge '{_admission.PatientName}' ({_admission.Ward}, Room {_admission.RoomNumber}) on {_dtpDischarge.Value:yyyy-MM-dd}?",
            "Confirm Discharge", MessageBoxButtons.YesNo, MessageBoxIcon.Question);
        if (confirm != DialogResult.Yes) return false;

        var result = await _service.DischargeAsync(_admission.AdmissionId, _dtpDischarge.Value);
        if (!result.Success)
        {
            ShowValidationError(result.ErrorMessage);
            return false;
        }

        StayDays = Math.Max(1, (_dtpDischarge.Value.Date - _admission.AdmissionDate.Date).Days + 1);
        return true;
    }
}
