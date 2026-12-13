using System.Globalization;
using HospitalManagementSystem.Models;
using HospitalManagementSystem.Services;
using HospitalManagementSystem.Utilities;

namespace HospitalManagementSystem.Forms;

/// <summary>
/// Billing screen: bills on top, payments of the selected bill below.
/// Bill status is derived from payments by <see cref="IBillService"/> -
/// the form never writes it directly. A payment can never exceed the
/// outstanding balance, and bills with payment history cannot be deleted.
/// </summary>
public class BillingForm : Form
{
    private readonly IBillService _service;

    // bill editor (left panel)
    private readonly TextBox _txtId = new();
    private readonly ComboBox _cboPatient = new();
    private readonly TextBox _txtDescription = new();
    private readonly DateTimePicker _dtpBillDate = new();
    private readonly TextBox _txtTotal = new();
    private readonly TextBox _txtStatus = new();
    private readonly Label _lblPaidBalance = new();
    private readonly Label _lblError = new();

    // search / grid
    private readonly TextBox _txtSearch = new();
    private readonly Label _lblCount = new();
    private readonly DataGridView _gridBills = new();
    private readonly DataGridView _gridPayments = new();

    // payment strip
    private readonly TextBox _txtAmount = new();
    private readonly DateTimePicker _dtpPayDate = new();
    private readonly ComboBox _cboMethod = new();
    private readonly TextBox _txtReference = new();
    private readonly Label _lblBalance = new();

    private int? _currentId;

    public BillingForm(IBillService service)
    {
        _service = service;
        BuildUi();
    }

    private void BuildUi()
    {
        Text = "Hospital Management System - Billing & Payments";
        Size = new Size(1280, 820);
        MinimumSize = new Size(1080, 740);
        StartPosition = FormStartPosition.CenterParent;
        BackColor = AppTheme.Background;
        Font = new Font("Segoe UI", 9.5F);

        // ---------------------------------------------------------------- header
        var header = new Panel { Dock = DockStyle.Top, Height = 60, BackColor = AppTheme.Surface };

        var lblTitle = new Label
        {
            Text = "Billing & Payments",
            Font = new Font("Segoe UI", 16F, FontStyle.Bold),
            ForeColor = AppTheme.TextDark,
            AutoSize = true,
            Location = new Point(20, 16)
        };

        var lblRule = new Label
        {
            Text = "Bill status is derived from payments: Unpaid / Partial / Paid",
            Font = new Font("Segoe UI", 8.5F),
            ForeColor = AppTheme.TextMuted,
            AutoSize = true,
            Anchor = AnchorStyles.Top | AnchorStyles.Right,
            Location = new Point(700, 34)
        };

        var lblUser = new Label
        {
            Text = SessionManager.DisplayName,
            Font = new Font("Segoe UI", 9F),
            ForeColor = AppTheme.TextMuted,
            AutoSize = true,
            Anchor = AnchorStyles.Top | AnchorStyles.Right,
            Location = new Point(700, 14)
        };

        header.Controls.Add(lblTitle);
        header.Controls.Add(lblUser);
        header.Controls.Add(lblRule);
        header.Resize += (_, _) =>
        {
            lblUser.Left = header.ClientSize.Width - lblUser.Width - 20;
            lblRule.Left = header.ClientSize.Width - lblRule.Width - 20;
        };

        // ------------------------------------------------------------ search bar
        var searchStrip = new Panel { Dock = DockStyle.Top, Height = 54, BackColor = AppTheme.SurfaceAlt };

        var lblSearch = new Label
        {
            Text = "Search:",
            AutoSize = true,
            Location = new Point(20, 19),
            ForeColor = AppTheme.TextDark
        };

        _txtSearch.Location = new Point(78, 15);
        _txtSearch.Size = new Size(300, 27);
        _txtSearch.MaxLength = 100;
        _txtSearch.PlaceholderText = "Patient, service description or status";
        _txtSearch.KeyDown += async (_, e) =>
        {
            if (e.KeyCode == Keys.Enter)
            {
                e.SuppressKeyPress = true;
                await SearchAsync();
            }
        };

        var btnSearch = CreateButton("Search", 392, 11, 96, 32, AppTheme.Primary, Color.White);
        btnSearch.Click += async (_, _) => await SearchAsync();

        var btnClearSearch = CreateButton("Clear", 498, 11, 96, 32, AppTheme.Surface, AppTheme.TextDark);
        btnClearSearch.FlatAppearance.BorderColor = AppTheme.Border;
        btnClearSearch.Click += async (_, _) =>
        {
            _txtSearch.Clear();
            await RefreshGridAsync();
        };

        var lblHint = new Label
        {
            Text = "Tip: press Enter to search",
            AutoSize = true,
            Location = new Point(610, 19),
            ForeColor = AppTheme.TextMuted,
            Font = new Font("Segoe UI", 8.5F)
        };

        _lblCount.AutoSize = true;
        _lblCount.ForeColor = AppTheme.TextMuted;
        _lblCount.Anchor = AnchorStyles.Top | AnchorStyles.Right;
        _lblCount.Location = new Point(900, 19);

        searchStrip.Controls.Add(lblSearch);
        searchStrip.Controls.Add(_txtSearch);
        searchStrip.Controls.Add(btnSearch);
        searchStrip.Controls.Add(btnClearSearch);
        searchStrip.Controls.Add(lblHint);
        searchStrip.Controls.Add(_lblCount);
        searchStrip.Resize += (_, _) => _lblCount.Left = searchStrip.ClientSize.Width - _lblCount.Width - 20;

        // -------------------------------------------------------------- toolbar
        var toolbar = new Panel { Dock = DockStyle.Top, Height = 50, BackColor = AppTheme.Surface };

        var btnAdd = CreateButton("Add Bill", 16, 8, 104, 34, AppTheme.Surface, AppTheme.TextDark);
        btnAdd.FlatAppearance.BorderColor = AppTheme.Border;
        btnAdd.Click += (_, _) => ClearForm();

        var btnEdit = CreateButton("Edit", 130, 8, 96, 34, AppTheme.Surface, AppTheme.TextDark);
        btnEdit.FlatAppearance.BorderColor = AppTheme.Border;
        btnEdit.Click += (_, _) => EditSelected();

        var btnDelete = CreateButton("Delete", 236, 8, 96, 34, AppTheme.Surface, AppTheme.Danger);
        btnDelete.FlatAppearance.BorderColor = AppTheme.Border;
        btnDelete.Click += async (_, _) => await DeleteSelectedAsync();

        var btnSave = CreateButton("Save", 342, 8, 104, 34, AppTheme.Primary, Color.White);
        btnSave.Font = new Font("Segoe UI", 9.5F, FontStyle.Bold);
        btnSave.Click += async (_, _) => await SaveAsync();

        var btnCancel = CreateButton("Cancel", 456, 8, 104, 34, AppTheme.Surface, AppTheme.TextDark);
        btnCancel.FlatAppearance.BorderColor = AppTheme.Border;
        btnCancel.Click += (_, _) => ClearForm();

        var btnRefresh = CreateButton("Refresh", 0, 8, 104, 34, AppTheme.Surface, AppTheme.TextDark);
        btnRefresh.FlatAppearance.BorderColor = AppTheme.Border;
        btnRefresh.Anchor = AnchorStyles.Top | AnchorStyles.Right;
        btnRefresh.Click += async (_, _) => await RefreshGridAsync();

        toolbar.Controls.Add(btnAdd);
        toolbar.Controls.Add(btnEdit);
        toolbar.Controls.Add(btnDelete);
        toolbar.Controls.Add(btnSave);
        toolbar.Controls.Add(btnCancel);
        toolbar.Controls.Add(btnRefresh);
        toolbar.Resize += (_, _) => btnRefresh.Left = toolbar.ClientSize.Width - btnRefresh.Width - 16;

        // ------------------------------------------------- bill editor (left)
        var inputPanel = new Panel { Dock = DockStyle.Left, Width = 340, BackColor = AppTheme.Surface };

        inputPanel.Controls.Add(CreateFieldLabel("Bill ID", 10));
        _txtId.Location = new Point(16, 30);
        _txtId.Size = new Size(308, 27);
        _txtId.ReadOnly = true;
        _txtId.BackColor = AppTheme.SurfaceAlt;
        _txtId.Text = "NEW";
        inputPanel.Controls.Add(_txtId);

        inputPanel.Controls.Add(CreateFieldLabel("Patient *", 66));
        _cboPatient.Location = new Point(16, 86);
        _cboPatient.Size = new Size(308, 30);
        _cboPatient.DropDownStyle = ComboBoxStyle.DropDownList;
        _cboPatient.DisplayMember = nameof(SelectionOption.Name);
        _cboPatient.ValueMember = nameof(SelectionOption.Id);
        inputPanel.Controls.Add(_cboPatient);

        inputPanel.Controls.Add(CreateFieldLabel("Service Description *", 122));
        _txtDescription.Location = new Point(16, 142);
        _txtDescription.Size = new Size(308, 50);
        _txtDescription.Multiline = true;
        _txtDescription.ScrollBars = ScrollBars.Vertical;
        _txtDescription.MaxLength = 250;
        inputPanel.Controls.Add(_txtDescription);

        inputPanel.Controls.Add(CreateFieldLabel("Bill Date *", 202));
        _dtpBillDate.Location = new Point(16, 222);
        _dtpBillDate.Size = new Size(308, 30);
        _dtpBillDate.Format = DateTimePickerFormat.Custom;
        _dtpBillDate.CustomFormat = "yyyy-MM-dd";
        _dtpBillDate.MinDate = new DateTime(1900, 1, 1);
        _dtpBillDate.MaxDate = new DateTime(2100, 12, 31);
        inputPanel.Controls.Add(_dtpBillDate);

        inputPanel.Controls.Add(CreateFieldLabel("Total Amount *", 258));
        _txtTotal.Location = new Point(16, 278);
        _txtTotal.Size = new Size(308, 27);
        _txtTotal.MaxLength = 18;
        inputPanel.Controls.Add(_txtTotal);

        inputPanel.Controls.Add(CreateFieldLabel("Status (derived)", 314));
        _txtStatus.Location = new Point(16, 334);
        _txtStatus.Size = new Size(308, 27);
        _txtStatus.ReadOnly = true;
        _txtStatus.BackColor = AppTheme.SurfaceAlt;
        _txtStatus.Text = Bill.StatusUnpaid;
        inputPanel.Controls.Add(_txtStatus);

        _lblPaidBalance.Location = new Point(16, 372);
        _lblPaidBalance.AutoSize = true;
        _lblPaidBalance.ForeColor = AppTheme.TextMuted;
        _lblPaidBalance.Text = "Paid: 0.00 · Balance: 0.00";
        inputPanel.Controls.Add(_lblPaidBalance);

        var lblNote = new Label
        {
            Text = "Bills with payments are kept as history\nand cannot be deleted.",
            AutoSize = false,
            Size = new Size(308, 34),
            Location = new Point(16, 398),
            ForeColor = AppTheme.TextMuted,
            Font = new Font("Segoe UI", 8.5F)
        };
        inputPanel.Controls.Add(lblNote);

        _lblError.Location = new Point(16, 438);
        _lblError.Size = new Size(308, 84);
        _lblError.ForeColor = AppTheme.Danger;
        _lblError.Font = new Font("Segoe UI", 9F);
        inputPanel.Controls.Add(_lblError);

        // -------------------------------------------- payments (bottom panel)
        var bottomPanel = new Panel { Dock = DockStyle.Bottom, Height = 240, BackColor = AppTheme.Surface };

        var paymentStrip = new Panel { Dock = DockStyle.Top, Height = 46, BackColor = AppTheme.SurfaceAlt };

        var lblRecord = new Label
        {
            Text = "Record payment:",
            AutoSize = true,
            Location = new Point(12, 14),
            ForeColor = AppTheme.TextDark,
            Font = new Font("Segoe UI", 9F, FontStyle.Bold)
        };

        _txtAmount.Location = new Point(118, 11);
        _txtAmount.Size = new Size(96, 27);
        _txtAmount.PlaceholderText = "Amount";

        _dtpPayDate.Location = new Point(222, 9);
        _dtpPayDate.Size = new Size(116, 30);
        _dtpPayDate.Format = DateTimePickerFormat.Custom;
        _dtpPayDate.CustomFormat = "yyyy-MM-dd";
        _dtpPayDate.MinDate = new DateTime(1900, 1, 1);
        _dtpPayDate.MaxDate = new DateTime(2100, 12, 31);

        _cboMethod.Location = new Point(346, 9);
        _cboMethod.Size = new Size(124, 30);
        _cboMethod.DropDownStyle = ComboBoxStyle.DropDownList;
        _cboMethod.Items.AddRange(new object[] { Payment.MethodCash, Payment.MethodCard, Payment.MethodBankTransfer });
        _cboMethod.SelectedIndex = 0;

        _txtReference.Location = new Point(478, 11);
        _txtReference.Size = new Size(124, 27);
        _txtReference.PlaceholderText = "Reference (optional)";
        _txtReference.MaxLength = 50;

        var btnAddPayment = CreateButton("Add Payment", 610, 8, 124, 32, AppTheme.Primary, Color.White);
        btnAddPayment.Click += async (_, _) => await AddPaymentAsync();

        _lblBalance.AutoSize = true;
        _lblBalance.ForeColor = AppTheme.TextDark;
        _lblBalance.Anchor = AnchorStyles.Top | AnchorStyles.Right;
        _lblBalance.Location = new Point(760, 14);
        _lblBalance.Text = "No bill selected";

        paymentStrip.Controls.Add(lblRecord);
        paymentStrip.Controls.Add(_txtAmount);
        paymentStrip.Controls.Add(_dtpPayDate);
        paymentStrip.Controls.Add(_cboMethod);
        paymentStrip.Controls.Add(_txtReference);
        paymentStrip.Controls.Add(btnAddPayment);
        paymentStrip.Controls.Add(_lblBalance);
        paymentStrip.Resize += (_, _) => _lblBalance.Left = paymentStrip.ClientSize.Width - _lblBalance.Width - 16;

        ConfigureGrid(_gridPayments);

        bottomPanel.Controls.Add(_gridPayments);
        bottomPanel.Controls.Add(paymentStrip); // added last -> docks on top

        // --------------------------------------------------- bills grid (fill)
        var billsPanel = new Panel { Dock = DockStyle.Fill, Padding = new Padding(12, 0, 14, 6) };
        ConfigureGrid(_gridBills);
        billsPanel.Controls.Add(_gridBills);

        // Dock order: last control added is laid out first.
        Controls.Add(billsPanel);
        Controls.Add(bottomPanel);
        Controls.Add(inputPanel);
        Controls.Add(toolbar);
        Controls.Add(searchStrip);
        Controls.Add(header);

        _gridBills.SelectionChanged += (_, _) => OnBillSelectionChanged();

        ClearForm();
    }

    protected override async void OnShown(EventArgs e)
    {
        base.OnShown(e);
        await LoadPatientsAsync();
        await RefreshGridAsync();
    }

    // ------------------------------------------------------------- operations

    private async Task LoadPatientsAsync()
    {
        try
        {
            var patients = await _service.GetPatientsAsync();
            _cboPatient.DataSource = patients.ToList();
            _cboPatient.SelectedIndex = -1;
        }
        catch (Exception ex)
        {
            ShowUnexpected(ex);
        }
    }

    private async Task RefreshGridAsync()
    {
        try
        {
            BindBills(await _service.GetAllAsync());
        }
        catch (Exception ex)
        {
            ShowUnexpected(ex);
        }
    }

    private async Task SearchAsync()
    {
        try
        {
            var rows = await _service.SearchAsync(_txtSearch.Text);
            BindBills(rows);

            if (rows.Count == 0 && !string.IsNullOrWhiteSpace(_txtSearch.Text))
            {
                MessageBox.Show(this, "No bills match your search.", "Search",
                    MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
        }
        catch (Exception ex)
        {
            ShowUnexpected(ex);
        }
    }

    private void BindBills(IReadOnlyList<BillListItem> rows)
    {
        _gridBills.DataSource = rows.ToList();
        ApplyBillHeaders();
        _lblCount.Text = $"{rows.Count} bill(s)";
        _lblCount.Left = Math.Max(0, _lblCount.Parent!.ClientSize.Width - _lblCount.Width - 20);
    }

    private async void OnBillSelectionChanged()
    {
        LoadSelectedIntoForm();

        if (_gridBills.CurrentRow?.DataBoundItem is not BillListItem bill)
        {
            _gridPayments.DataSource = null;
            _lblBalance.Text = "No bill selected";
            return;
        }

        try
        {
            var payments = await _service.GetPaymentsAsync(bill.BillId);
            _gridPayments.DataSource = payments.ToList();
            ApplyPaymentHeaders();
            _lblBalance.Text =
                $"Bill #{bill.BillId} · total {bill.TotalAmount:N2} · paid {bill.PaidAmount:N2} · " +
                $"balance {bill.OutstandingBalance:N2} ({bill.Status})";
            _lblBalance.Left = Math.Max(0, _lblBalance.Parent!.ClientSize.Width - _lblBalance.Width - 16);
        }
        catch (Exception ex)
        {
            ShowUnexpected(ex);
        }
    }

    private async Task SaveAsync()
    {
        ShowError(string.Empty);

        if (!TryParseAmount(_txtTotal.Text, out var total))
        {
            ShowError("Enter a valid total amount (e.g. 250.50).");
            return;
        }

        var bill = new Bill
        {
            BillId = _currentId ?? 0,
            PatientId = _cboPatient.SelectedValue is int patientId ? patientId : 0,
            ServiceDescription = _txtDescription.Text,
            TotalAmount = total,
            BillDate = _dtpBillDate.Value.Date + DateTime.Now.TimeOfDay,
            Status = _txtStatus.Text
        };

        try
        {
            var result = await _service.SaveAsync(bill, isNew: _currentId is null);
            if (!result.Success)
            {
                ShowError(result.ErrorMessage);
                return;
            }

            MessageBox.Show(this,
                _currentId is null ? "Bill created successfully." : "Bill updated successfully.",
                "Saved", MessageBoxButtons.OK, MessageBoxIcon.Information);

            ClearForm();
            await RefreshGridAsync();
        }
        catch (Exception ex)
        {
            ShowUnexpected(ex);
        }
    }

    private async Task DeleteSelectedAsync()
    {
        if (_gridBills.CurrentRow?.DataBoundItem is not BillListItem bill)
        {
            MessageBox.Show(this, "Select a bill in the list first.", "Delete",
                MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return;
        }

        var confirm = MessageBox.Show(this,
            $"Delete bill #{bill.BillId} for {bill.PatientName} " +
            $"({bill.ServiceDescription}, {bill.TotalAmount:N2})?\n\n" +
            "This cannot be undone.",
            "Confirm Delete", MessageBoxButtons.YesNo, MessageBoxIcon.Warning);

        if (confirm != DialogResult.Yes)
        {
            return;
        }

        try
        {
            var result = await _service.DeleteAsync(bill.BillId);
            if (!result.Success)
            {
                MessageBox.Show(this, result.ErrorMessage, "Cannot Delete",
                    MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            MessageBox.Show(this, "Bill deleted successfully.", "Deleted",
                MessageBoxButtons.OK, MessageBoxIcon.Information);

            ClearForm();
            await RefreshGridAsync();
        }
        catch (Exception ex)
        {
            ShowUnexpected(ex);
        }
    }

    private async Task AddPaymentAsync()
    {
        if (_gridBills.CurrentRow?.DataBoundItem is not BillListItem bill)
        {
            MessageBox.Show(this, "Select a bill first - payments are recorded against it.",
                "Add Payment", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return;
        }

        if (!TryParseAmount(_txtAmount.Text, out var amount))
        {
            MessageBox.Show(this, "Enter a valid payment amount (e.g. 150.00).",
                "Add Payment", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return;
        }

        var reference = string.IsNullOrWhiteSpace(_txtReference.Text)
            ? null
            : _txtReference.Text.Trim();

        var payment = new Payment
        {
            BillId = bill.BillId,
            AmountPaid = amount,
            PaymentDate = _dtpPayDate.Value.Date + DateTime.Now.TimeOfDay,
            PaymentMethod = _cboMethod.SelectedItem as string ?? Payment.MethodCash,
            ReferenceNumber = reference
        };

        try
        {
            var result = await _service.AddPaymentAsync(payment);
            if (!result.Success)
            {
                MessageBox.Show(this, result.ErrorMessage, "Cannot Add Payment",
                    MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            _txtAmount.Clear();
            _txtReference.Clear();

            MessageBox.Show(this,
                $"Payment of {amount:N2} recorded. Bill status updated.",
                "Payment Recorded", MessageBoxButtons.OK, MessageBoxIcon.Information);

            await RefreshGridAsync();
        }
        catch (Exception ex)
        {
            ShowUnexpected(ex);
        }
    }

    private void EditSelected()
    {
        if (_gridBills.CurrentRow?.DataBoundItem is null)
        {
            MessageBox.Show(this, "Select a bill in the list first.", "Edit",
                MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return;
        }

        LoadSelectedIntoForm();
        _cboPatient.Focus();
    }

    // ------------------------------------------------------------ form state

    private void LoadSelectedIntoForm()
    {
        if (_gridBills.CurrentRow?.DataBoundItem is not BillListItem bill)
        {
            return;
        }

        _currentId = bill.BillId;
        _txtId.Text = bill.BillId.ToString();
        _cboPatient.SelectedValue = bill.PatientId;
        _txtDescription.Text = bill.ServiceDescription;
        _dtpBillDate.Value = bill.BillDate.Date;
        _txtTotal.Text = bill.TotalAmount.ToString("N2");
        _txtStatus.Text = bill.Status;
        _lblPaidBalance.Text = $"Paid: {bill.PaidAmount:N2} · Balance: {bill.OutstandingBalance:N2}";
        ShowError(string.Empty);
    }

    private void ClearForm()
    {
        _currentId = null;
        _txtId.Text = "NEW";
        _cboPatient.SelectedIndex = -1;
        _txtDescription.Clear();
        _dtpBillDate.Value = DateTime.Today;
        _txtTotal.Clear();
        _txtStatus.Text = Bill.StatusUnpaid;
        _lblPaidBalance.Text = "Paid: 0.00 · Balance: 0.00";
        ShowError(string.Empty);
        _cboPatient.Focus();
    }

    private void ShowError(string message) => _lblError.Text = message;

    private static bool TryParseAmount(string text, out decimal amount)
    {
        if (decimal.TryParse(text, NumberStyles.Number, CultureInfo.CurrentCulture, out amount))
        {
            return true;
        }

        return decimal.TryParse(text, NumberStyles.Number, CultureInfo.InvariantCulture, out amount);
    }

    private void ShowUnexpected(Exception ex)
    {
        AppLogger.LogError($"UI ({GetType().Name})", ex);
        var connectionProblem = ex is System.Data.Common.DbException
                                || ex.InnerException is System.Data.Common.DbException;

        if (connectionProblem)
        {
            MessageBox.Show(this,
                "Cannot reach the database server.\n\n" +
                "Check that SQL Server is running:\n" +
                "    sudo docker compose up -d",
                "Database Connection Error",
                MessageBoxButtons.OK,
                MessageBoxIcon.Error);
            return;
        }

        MessageBox.Show(this, $"Unexpected error:\n\n{ex.Message}", "Error",
            MessageBoxButtons.OK, MessageBoxIcon.Error);
    }

    // ------------------------------------------------------------- UI helpers

    private static Label CreateFieldLabel(string text, int top) => new()
    {
        Text = text,
        AutoSize = true,
        Location = new Point(16, top),
        ForeColor = AppTheme.TextDark,
        Font = new Font("Segoe UI", 9F, FontStyle.Bold)
    };

    private static Button CreateButton(string text, int x, int y, int width, int height,
        Color backColor, Color foreColor)
    {
        var button = new Button
        {
            Text = text,
            Location = new Point(x, y),
            Size = new Size(width, height),
            FlatStyle = FlatStyle.Flat,
            BackColor = backColor,
            ForeColor = foreColor,
            Cursor = Cursors.Hand,
            TabStop = false
        };
        button.FlatAppearance.BorderSize = 1;
        button.FlatAppearance.BorderColor = AppTheme.Border;
        return button;
    }

    private static void ConfigureGrid(DataGridView grid)
    {
        grid.Dock = DockStyle.Fill;
        grid.ReadOnly = true;
        grid.AllowUserToAddRows = false;
        grid.AllowUserToDeleteRows = false;
        grid.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
        grid.MultiSelect = false;
        grid.RowHeadersVisible = false;
        grid.BackgroundColor = AppTheme.Surface;
        grid.BorderStyle = BorderStyle.FixedSingle;
        grid.EnableHeadersVisualStyles = false;
        grid.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;
        grid.RowTemplate.Height = 28;

        grid.ColumnHeadersDefaultCellStyle.BackColor = AppTheme.SurfaceAlt;
        grid.ColumnHeadersDefaultCellStyle.ForeColor = AppTheme.TextDark;
        grid.ColumnHeadersDefaultCellStyle.Font = new Font("Segoe UI", 9F, FontStyle.Bold);
        grid.ColumnHeadersDefaultCellStyle.Padding = new Padding(6, 0, 6, 0);

        grid.DefaultCellStyle.ForeColor = AppTheme.TextDark;
        grid.DefaultCellStyle.Padding = new Padding(6, 0, 6, 0);
        grid.DefaultCellStyle.SelectionBackColor = Color.FromArgb(200, 220, 240);
        grid.DefaultCellStyle.SelectionForeColor = AppTheme.TextDark;
        grid.AlternatingRowsDefaultCellStyle.BackColor = AppTheme.SurfaceAlt;
    }

    private void ApplyBillHeaders()
    {
        SetHeader(_gridBills, nameof(BillListItem.BillId), "ID");
        SetHeader(_gridBills, nameof(BillListItem.BillDate), "Bill Date", "yyyy-MM-dd");
        SetHeader(_gridBills, nameof(BillListItem.PatientName), "Patient");
        SetHeader(_gridBills, nameof(BillListItem.ServiceDescription), "Service");
        SetHeader(_gridBills, nameof(BillListItem.TotalAmount), "Total", "N2");
        SetHeader(_gridBills, nameof(BillListItem.PaidAmount), "Paid", "N2");
        SetHeader(_gridBills, nameof(BillListItem.OutstandingBalance), "Balance", "N2");
        SetHeader(_gridBills, nameof(BillListItem.Status), "Status");

        if (_gridBills.Columns.Contains(nameof(BillListItem.PatientId)))
        {
            _gridBills.Columns[nameof(BillListItem.PatientId)].Visible = false;
        }
    }

    private void ApplyPaymentHeaders()
    {
        SetHeader(_gridPayments, nameof(PaymentListItem.PaymentId), "ID");
        SetHeader(_gridPayments, nameof(PaymentListItem.PaymentDate), "Date", "yyyy-MM-dd HH:mm");
        SetHeader(_gridPayments, nameof(PaymentListItem.AmountPaid), "Amount", "N2");
        SetHeader(_gridPayments, nameof(PaymentListItem.PaymentMethod), "Method");
        SetHeader(_gridPayments, nameof(PaymentListItem.ReferenceNumber), "Reference");

        if (_gridPayments.Columns.Contains(nameof(PaymentListItem.BillId)))
        {
            _gridPayments.Columns[nameof(PaymentListItem.BillId)].Visible = false;
        }
    }

    private static void SetHeader(DataGridView grid, string columnName, string header, string? format = null)
    {
        if (!grid.Columns.Contains(columnName))
        {
            return;
        }

        var column = grid.Columns[columnName];
        column.HeaderText = header;
        column.SortMode = DataGridViewColumnSortMode.NotSortable;

        if (format is not null)
        {
            column.DefaultCellStyle.Format = format;
        }
    }
}
