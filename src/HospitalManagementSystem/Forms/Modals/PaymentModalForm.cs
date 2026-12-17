using System.Globalization;
using HospitalManagementSystem.Models;
using HospitalManagementSystem.Services;
using HospitalManagementSystem.Ui;
using HospitalManagementSystem.Utilities;

namespace HospitalManagementSystem.Forms.Modals;

/// <summary>
/// Modal dialog for recording a payment against an open bill.
/// </summary>
public sealed class PaymentModalForm : BaseModalForm
{
    private readonly IBillService _service;
    private readonly BillListItem _bill;

    private readonly TextBox _txtAmount = UiHelper.CreateTextBox(18, placeholder: "0.00");
    private readonly DateTimePicker _dtpPayDate = UiHelper.CreateDatePicker();
    private readonly ComboBox _cboMethod = UiHelper.CreateComboBox();
    private readonly TextBox _txtReference = UiHelper.CreateTextBox(50, placeholder: "Optional receipt or transaction ref");

    public PaymentModalForm(IBillService service, BillListItem bill)
        : base($"Record Payment — Bill #{bill.BillId}", "Record Payment", width: 440)
    {
        _service = service;
        _bill = bill;

        var summary = new Label
        {
            Text = $"{bill.PatientName} · {bill.ServiceDescription}\n" +
                   $"Total: {bill.TotalAmount:N2}   Paid: {bill.PaidAmount:N2}   Balance: {bill.OutstandingBalance:N2}",
            AutoSize = true,
            MaximumSize = new Size(390, 0),
            ForeColor = AppTheme.TextDark,
            BackColor = AppTheme.SurfaceAlt,
            Padding = new Padding(10, 8, 10, 8),
            Margin = new Padding(0, 2, 0, 6)
        };

        var amountRow = new Panel { Dock = DockStyle.Fill, Height = 30, Margin = new Padding(0, 0, 0, 2) };
        var btnFill = UiHelper.CreateSecondaryButton("Full Balance", 104, 28);
        btnFill.Dock = DockStyle.Right;
        btnFill.Margin = new Padding(6, 0, 0, 0);
        btnFill.Click += (_, _) => _txtAmount.Text = bill.OutstandingBalance.ToString("F2", CultureInfo.InvariantCulture);

        _txtAmount.Dock = DockStyle.Fill;
        _txtAmount.Text = bill.OutstandingBalance.ToString("F2", CultureInfo.InvariantCulture);
        amountRow.Controls.Add(_txtAmount);
        amountRow.Controls.Add(btnFill);

        _dtpPayDate.MinDate = new DateTime(1900, 1, 1);
        _dtpPayDate.MaxDate = new DateTime(2100, 12, 31);
        _dtpPayDate.Value = DateTime.Today;

        _cboMethod.Items.AddRange([Payment.MethodCash, Payment.MethodCard, Payment.MethodBankTransfer]);
        _cboMethod.SelectedIndex = 0;

        AddControlRow(summary);
        AddField("Payment Amount *", amountRow);
        AddField("Payment Date *", _dtpPayDate);
        AddField("Payment Method *", _cboMethod);
        AddField("Reference", _txtReference);

        FinalizeLayout();
    }

    protected override async Task<bool> OnSubmitAsync()
    {
        if (!UiHelper.TryParseAmount(_txtAmount.Text, out var amount))
        {
            ShowValidationError("Enter a valid payment amount (e.g. 150.00).");
            return false;
        }

        var reference = string.IsNullOrWhiteSpace(_txtReference.Text) ? null : _txtReference.Text.Trim();
        var payment = new Payment
        {
            BillId = _bill.BillId,
            AmountPaid = amount,
            PaymentDate = _dtpPayDate.Value.Date + DateTime.Now.TimeOfDay,
            PaymentMethod = _cboMethod.SelectedItem as string ?? Payment.MethodCash,
            ReferenceNumber = reference
        };

        var result = await _service.AddPaymentAsync(payment);
        if (!result.Success)
        {
            ShowValidationError(result.ErrorMessage);
            return false;
        }

        return true;
    }
}
