using HospitalManagementSystem.Models;
using HospitalManagementSystem.Services;
using HospitalManagementSystem.Ui;

namespace HospitalManagementSystem.Forms.Modals;

/// <summary>
/// Modal dialog for creating or editing a patient bill.
/// </summary>
public sealed class BillModalForm : BaseModalForm
{
    private readonly IBillService _service;
    private readonly BillListItem? _existing;

    private readonly ComboBox _cboPatient = UiHelper.CreateComboBox();
    private readonly TextBox _txtDescription = UiHelper.CreateMultilineTextBox(250, 60);
    private readonly DateTimePicker _dtpBillDate = UiHelper.CreateDatePicker();
    private readonly TextBox _txtTotal = UiHelper.CreateTextBox(18, placeholder: "0.00");

    public int? SavedBillId { get; private set; }

    public BillModalForm(
        IBillService service,
        IReadOnlyList<SelectionOption> patients,
        BillListItem? existing = null,
        int? prefillPatientId = null,
        string? prefillDescription = null)
        : base(existing is null ? "Create Bill" : $"Edit Bill #{existing.BillId}", "Save")
    {
        _service = service;
        _existing = existing;

        _cboPatient.DisplayMember = nameof(SelectionOption.Name);
        _cboPatient.ValueMember = nameof(SelectionOption.Id);
        _cboPatient.DataSource = patients.ToList();

        _dtpBillDate.MinDate = new DateTime(1900, 1, 1);
        _dtpBillDate.MaxDate = new DateTime(2100, 12, 31);

        AddField("Patient *", _cboPatient);
        AddField("Service Description *", _txtDescription);
        AddField("Bill Date *", _dtpBillDate);
        AddField("Total Amount *", _txtTotal);

        if (existing is not null)
        {
            _cboPatient.SelectedValue = existing.PatientId;
            _cboPatient.Enabled = existing.PaidAmount <= 0m;
            _txtDescription.Text = existing.ServiceDescription;
            _dtpBillDate.Value = existing.BillDate.Date;
            _txtTotal.Text = existing.TotalAmount.ToString("N2");
        }
        else
        {
            _cboPatient.SelectedIndex = -1;
            if (prefillPatientId is int pid)
            {
                _cboPatient.SelectedValue = pid;
            }
            if (!string.IsNullOrWhiteSpace(prefillDescription))
            {
                _txtDescription.Text = prefillDescription;
            }
            _dtpBillDate.Value = DateTime.Today;
        }

        FinalizeLayout();
    }

    protected override async Task<bool> OnSubmitAsync()
    {
        if (!UiHelper.TryParseAmount(_txtTotal.Text, out var total))
        {
            ShowValidationError("Enter a valid total amount (e.g. 250.50).");
            return false;
        }

        var isNew = _existing is null;
        var billDate = _existing is not null
            ? _dtpBillDate.Value.Date + _existing.BillDate.TimeOfDay
            : _dtpBillDate.Value.Date + DateTime.Now.TimeOfDay;

        var bill = new Bill
        {
            BillId = _existing?.BillId ?? 0,
            PatientId = _cboPatient.SelectedValue is int patientId ? patientId : 0,
            ServiceDescription = _txtDescription.Text,
            TotalAmount = total,
            BillDate = billDate,
            Status = _existing?.Status ?? Bill.StatusUnpaid
        };

        var result = await _service.SaveAsync(bill, isNew);
        if (!result.Success)
        {
            ShowValidationError(result.ErrorMessage);
            return false;
        }

        SavedBillId = result.Data?.BillId ?? _existing?.BillId;
        return true;
    }
}
