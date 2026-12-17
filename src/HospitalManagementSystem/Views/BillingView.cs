using HospitalManagementSystem.Forms.Modals;
using HospitalManagementSystem.Models;
using HospitalManagementSystem.Services;
using HospitalManagementSystem.Ui;
using HospitalManagementSystem.Utilities;

namespace HospitalManagementSystem.Views;

public class BillingView : BaseModuleView
{
    private readonly IBillService _service;

    private readonly TextBox _txtSearch = new();
    private readonly ComboBox _cboFilterStatus = new() { Size = new Size(185, 29) };
    private readonly Label _lblCount = new();
    private readonly DataGridView _gridBills = new();
    private readonly DataGridView _gridPayments = new();

    private readonly Button _btnAddPayment = UiHelper.CreatePrimaryButton("+ Add Payment", 132, 30);
    private readonly Button _btnVoidPayment = UiHelper.CreateDangerButton("Void Payment", 112, 30);
    private readonly Button _btnReceipt = UiHelper.CreateSecondaryButton("Receipt", 84, 30);
    private readonly Label _lblBalance = new();

    private Button _btnAdd = null!;
    private Button _btnEdit = null!;
    private Button _btnDelete = null!;
    private Button _btnRefresh = null!;
    private Button _btnSearch = null!;

    private int? _selectedBillId;
    private bool _isBinding;
    private int? _pendingBillIdForPayments;
    private bool _loadingPayments;
    private IReadOnlyList<SelectionOption> _patients = Array.Empty<SelectionOption>();
    private IReadOnlyList<BillListItem> _allBills = Array.Empty<BillListItem>();
    private IReadOnlyList<BillListItem> _visibleBills = Array.Empty<BillListItem>();
    private IReadOnlyList<PaymentListItem> _payments = Array.Empty<PaymentListItem>();

    public override string Title => "Billing & Payments";

    public BillingView(IBillService service)
    {
        _service = service;
        BuildUi();
    }

    private void BuildUi()
    {
        _cboFilterStatus.Items.AddRange(["All Bills", "Open (Unpaid & Partial)", Bill.StatusUnpaid, Bill.StatusPartial, Bill.StatusPaid]);
        _cboFilterStatus.SelectedIndex = 0;
        _cboFilterStatus.SelectedIndexChanged += (_, _) => { if (!_isBinding) ApplyFilters(); };

        var searchStrip = UiHelper.CreateSearchStrip(
            _txtSearch,
            "Search bills by patient, service or status...",
            280,
            _lblCount,
            SearchAsync,
            async () =>
            {
                _txtSearch.Clear();
                _isBinding = true;
                _cboFilterStatus.SelectedIndex = 0;
                _isBinding = false;
                await RefreshGridAsync();
            },
            out _btnSearch,
            _cboFilterStatus);

        _btnAdd = UiHelper.CreatePrimaryButton("+ Create Bill", 122, 32);
        _btnAdd.Click += async (_, _) => await OpenAddBillModalAsync();

        _btnEdit = UiHelper.CreateSecondaryButton("Edit", 80, 32);
        _btnEdit.Click += async (_, _) => await OpenEditBillModalAsync();

        _btnDelete = UiHelper.CreateDangerButton("Delete", 84, 32);
        _btnDelete.Click += async (_, _) => await DeleteSelectedAsync();

        _btnRefresh = UiHelper.CreateSecondaryButton("Refresh", 88, 32);
        _btnRefresh.Click += async (_, _) => await RefreshGridAsync(_selectedBillId);

        var toolbar = UiHelper.CreateActionToolbar(_btnRefresh, _btnAdd, _btnEdit, _btnDelete);

        var content = new Panel
        {
            Dock = DockStyle.Fill,
            Padding = new Padding(14, 10, 14, 14),
            BackColor = AppTheme.Background
        };

        var split = UiHelper.CreateSplitContainer(
            splitterDistance: 320,
            panel1MinSize: 160,
            panel2MinSize: 190,
            orientation: Orientation.Horizontal,
            fixedPanel: FixedPanel.None);

        UiHelper.ConfigureGrid(_gridBills);
        UiHelper.AttachStatusFormatting(_gridBills, nameof(BillListItem.Status));
        UiHelper.AttachColumnSorting(_gridBills, () => _visibleBills, rows => BindBills(rows, _selectedBillId));
        UiHelper.AttachRowDoubleClick(_gridBills, () => _ = OpenEditBillModalAsync());
        _gridBills.SelectionChanged += async (_, _) =>
        {
            if (!_isBinding) await OnBillSelectionChangedAsync();
        };

        split.Panel1.Controls.Add(_gridBills);
        split.Panel2.Controls.Add(BuildPaymentsPanel());
        content.Controls.Add(split);

        Controls.Add(content);
        Controls.Add(toolbar);
        Controls.Add(searchStrip);

        UpdatePaymentActionsState(null);
    }

    private Panel BuildPaymentsPanel()
    {
        var panel = new Panel { Dock = DockStyle.Fill, BackColor = AppTheme.Surface };

        var headerStrip = new Panel { Dock = DockStyle.Top, Height = 36, BackColor = AppTheme.Surface, Padding = new Padding(12, 8, 12, 4) };
        var lblPayTitle = new Label
        {
            Text = "Payments",
            Font = UiHelper.SectionFont,
            ForeColor = AppTheme.TextDark,
            Dock = DockStyle.Left,
            AutoSize = true
        };

        _lblBalance.Dock = DockStyle.Right;
        _lblBalance.AutoSize = true;
        _lblBalance.Font = UiHelper.SmallBoldFont;
        _lblBalance.ForeColor = AppTheme.Primary;
        _lblBalance.Text = "Select a bill";

        headerStrip.Controls.Add(lblPayTitle);
        headerStrip.Controls.Add(_lblBalance);

        var actionStrip = new FlowLayoutPanel
        {
            Dock = DockStyle.Top,
            Height = 42,
            BackColor = AppTheme.SurfaceAlt,
            FlowDirection = FlowDirection.LeftToRight,
            WrapContents = false,
            Padding = new Padding(12, 6, 12, 6)
        };

        _btnAddPayment.Click += async (_, _) => await OpenAddPaymentModalAsync();
        _btnVoidPayment.Visible = Permissions.CanVoidPayments;
        _btnVoidPayment.Click += async (_, _) => await VoidSelectedPaymentAsync();
        _btnReceipt.Click += async (_, _) => await ExportReceiptAsync();

        actionStrip.Controls.Add(_btnAddPayment);
        if (Permissions.CanVoidPayments) actionStrip.Controls.Add(_btnVoidPayment);
        actionStrip.Controls.Add(_btnReceipt);

        UiHelper.ConfigureGrid(_gridPayments, 28);
        UiHelper.AttachColumnSorting(_gridPayments, () => _payments, BindPayments);

        panel.Controls.Add(_gridPayments);
        panel.Controls.Add(actionStrip);
        panel.Controls.Add(headerStrip);
        return panel;
    }

    public override async Task OnActivatedAsync(NavigationRequest? request = null)
    {
        await LoadPatientsAsync();
        await RefreshGridAsync();

        if (request?.OpenCreateModal == true || request?.PatientId is not null)
        {
            await OpenAddBillModalAsync(request?.PatientId, request?.PrefillDescription);
        }
    }

    public override void HandleShortcut(Keys keyData)
    {
        if (keyData == (Keys.Control | Keys.F)) { _txtSearch.Focus(); _txtSearch.SelectAll(); }
        else if (keyData == Keys.F5) _ = RefreshGridAsync(_selectedBillId);
        else if (keyData == (Keys.Control | Keys.N)) _ = OpenAddBillModalAsync();
    }

    private async Task LoadPatientsAsync()
    {
        try
        {
            _patients = await _service.GetPatientsAsync();
        }
        catch (Exception ex)
        {
            ShowUnexpected(ex);
        }
    }

    private async Task RefreshGridAsync(int? selectBillId = null)
    {
        await RunBusyAsync(async () =>
        {
            try
            {
                _allBills = await _service.GetAllAsync();
                ApplyFilters(selectBillId);
            }
            catch (Exception ex)
            {
                ShowUnexpected(ex);
            }
        }, _btnRefresh, _btnAdd, _btnEdit, _btnDelete, _btnSearch, _btnAddPayment);
    }

    private async Task SearchAsync()
    {
        await RunBusyAsync(async () =>
        {
            try
            {
                _allBills = await _service.SearchAsync(_txtSearch.Text);
                ApplyFilters();

                if (_visibleBills.Count == 0 && !string.IsNullOrWhiteSpace(_txtSearch.Text))
                {
                    MessageBox.Show(FindForm(), "No bills match your search.", "Search",
                        MessageBoxButtons.OK, MessageBoxIcon.Information);
                }
            }
            catch (Exception ex)
            {
                ShowUnexpected(ex);
            }
        }, _btnSearch, _btnRefresh);
    }

    private async Task OpenAddBillModalAsync(int? prefillPatientId = null, string? prefillDescription = null)
    {
        using var modal = new BillModalForm(_service, _patients, prefillPatientId: prefillPatientId, prefillDescription: prefillDescription);
        if (modal.ShowDialog(FindForm()) == DialogResult.OK)
        {
            await RefreshGridAsync(modal.SavedBillId);
        }
    }

    private async Task OpenEditBillModalAsync()
    {
        if (_gridBills.CurrentRow?.DataBoundItem is not BillListItem bill)
        {
            MessageBox.Show(FindForm(), "Select a bill first.", "Edit",
                MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return;
        }

        using var modal = new BillModalForm(_service, _patients, existing: bill);
        if (modal.ShowDialog(FindForm()) == DialogResult.OK)
        {
            await RefreshGridAsync(bill.BillId);
        }
    }

    private async Task DeleteSelectedAsync()
    {
        if (_gridBills.CurrentRow?.DataBoundItem is not BillListItem bill)
        {
            MessageBox.Show(FindForm(), "Select a bill first.", "Delete",
                MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return;
        }

        var confirm = MessageBox.Show(FindForm(),
            $"Delete bill #{bill.BillId} for {bill.PatientName} ({bill.ServiceDescription}, {bill.TotalAmount:N2})?\n\nThis cannot be undone.",
            "Confirm Delete", MessageBoxButtons.YesNo, MessageBoxIcon.Warning);
        if (confirm != DialogResult.Yes) return;

        await RunBusyAsync(async () =>
        {
            try
            {
                var result = await _service.DeleteAsync(bill.BillId);
                if (!result.Success)
                {
                    MessageBox.Show(FindForm(), result.ErrorMessage, "Cannot Delete",
                        MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return;
                }

                _selectedBillId = null;
                await RefreshGridAsync();
            }
            catch (Exception ex)
            {
                ShowUnexpected(ex);
            }
        }, _btnDelete, _btnEdit, _btnAdd);
    }

    private async Task OpenAddPaymentModalAsync()
    {
        if (_gridBills.CurrentRow?.DataBoundItem is not BillListItem bill)
        {
            MessageBox.Show(FindForm(), "Select a bill first.", "Add Payment",
                MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return;
        }

        if (bill.OutstandingBalance <= 0m)
        {
            MessageBox.Show(FindForm(), "This bill is already paid in full.", "Add Payment",
                MessageBoxButtons.OK, MessageBoxIcon.Information);
            return;
        }

        using var modal = new PaymentModalForm(_service, bill);
        if (modal.ShowDialog(FindForm()) == DialogResult.OK)
        {
            await RefreshGridAsync(bill.BillId);
        }
    }

    private async Task VoidSelectedPaymentAsync()
    {
        if (_gridPayments.CurrentRow?.DataBoundItem is not PaymentListItem payment)
        {
            MessageBox.Show(FindForm(), "Select a payment row first.", "Void Payment",
                MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return;
        }

        var confirm = MessageBox.Show(FindForm(),
            $"Void payment #{payment.PaymentId} of {payment.AmountPaid:N2} ({payment.PaymentMethod})?\n\nThe bill's paid total and status will be recalculated.",
            "Confirm Void Payment", MessageBoxButtons.YesNo, MessageBoxIcon.Warning);
        if (confirm != DialogResult.Yes) return;

        await RunBusyAsync(async () =>
        {
            try
            {
                var result = await _service.VoidPaymentAsync(payment.PaymentId);
                if (!result.Success)
                {
                    MessageBox.Show(FindForm(), result.ErrorMessage, "Cannot Void Payment",
                        MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return;
                }

                await RefreshGridAsync(payment.BillId);
            }
            catch (Exception ex)
            {
                ShowUnexpected(ex);
            }
        }, _btnVoidPayment, _btnAddPayment);
    }

    private async Task ExportReceiptAsync()
    {
        if (_gridBills.CurrentRow?.DataBoundItem is not BillListItem bill)
        {
            MessageBox.Show(FindForm(), "Select a bill first.", "Receipt",
                MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return;
        }

        try
        {
            var receipt = await _service.GetReceiptAsync(bill.BillId);
            if (receipt is null)
            {
                MessageBox.Show(FindForm(), "Bill could not be found.", "Receipt",
                    MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            using var dialog = new SaveFileDialog
            {
                Filter = "HTML Receipt (*.html)|*.html",
                FileName = $"receipt_bill_{bill.BillId}_{DateTime.Now:yyyyMMdd}.html",
                Title = "Save Receipt"
            };
            if (dialog.ShowDialog(FindForm()) != DialogResult.OK) return;

            File.WriteAllText(dialog.FileName, ReceiptBuilder.BuildHtml(receipt), System.Text.Encoding.UTF8);
            MessageBox.Show(FindForm(), $"Receipt saved to:\n{dialog.FileName}",
                "Receipt Exported", MessageBoxButtons.OK, MessageBoxIcon.Information);
        }
        catch (Exception ex)
        {
            ShowUnexpected(ex);
        }
    }

    private void ApplyFilters(int? selectBillId = null)
    {
        IEnumerable<BillListItem> query = _allBills;
        query = _cboFilterStatus.SelectedIndex switch
        {
            1 => query.Where(b => b.Status != Bill.StatusPaid),
            2 => query.Where(b => b.Status == Bill.StatusUnpaid),
            3 => query.Where(b => b.Status == Bill.StatusPartial),
            4 => query.Where(b => b.Status == Bill.StatusPaid),
            _ => query
        };

        BindBills(query.ToList(), selectBillId);
    }

    private void BindBills(IReadOnlyList<BillListItem> rows, int? selectBillId = null)
    {
        _visibleBills = rows;
        _isBinding = true;
        try
        {
            _gridBills.DataSource = rows.ToList();
            ApplyBillHeaders();
            _gridBills.ClearSelection();
            _gridBills.CurrentCell = null;

            if (selectBillId is not null)
            {
                foreach (DataGridViewRow r in _gridBills.Rows)
                {
                    if (r.DataBoundItem is BillListItem item && item.BillId == selectBillId.Value)
                    {
                        r.Selected = true;
                        _gridBills.CurrentCell = r.Cells[nameof(BillListItem.PatientName)];
                        break;
                    }
                }
            }
        }
        finally
        {
            _isBinding = false;
        }

        _lblCount.Text = $"{rows.Count} bill(s)";

        if (selectBillId is not null)
        {
            _ = OnBillSelectionChangedAsync();
        }
        else
        {
            _selectedBillId = null;
            _gridPayments.DataSource = null;
            _lblBalance.Text = "Select a bill";
            UpdatePaymentActionsState(null);
        }
    }

    private async Task OnBillSelectionChangedAsync()
    {
        if (_gridBills.CurrentRow?.DataBoundItem is not BillListItem bill)
        {
            _selectedBillId = null;
            _gridPayments.DataSource = null;
            _lblBalance.Text = "Select a bill";
            UpdatePaymentActionsState(null);
            return;
        }

        _selectedBillId = bill.BillId;
        await QueueLoadPaymentsAsync(bill);
    }

    private async Task QueueLoadPaymentsAsync(BillListItem bill)
    {
        _pendingBillIdForPayments = bill.BillId;
        if (_loadingPayments) return;

        _loadingPayments = true;
        try
        {
            while (_pendingBillIdForPayments is int nextBillId)
            {
                _pendingBillIdForPayments = null;
                var payments = await _service.GetPaymentsAsync(nextBillId);
                if (_pendingBillIdForPayments is not null) continue;

                BindPayments(payments);
                var currentBill = _visibleBills.FirstOrDefault(b => b.BillId == nextBillId) ?? bill;
                _lblBalance.Text =
                    $"Bill #{currentBill.BillId} · Total {currentBill.TotalAmount:N2} · Paid {currentBill.PaidAmount:N2} · Balance {currentBill.OutstandingBalance:N2} ({currentBill.Status})";
                UpdatePaymentActionsState(currentBill);
            }
        }
        catch (Exception ex)
        {
            ShowUnexpected(ex);
        }
        finally
        {
            _loadingPayments = false;
        }
    }

    private void BindPayments(IReadOnlyList<PaymentListItem> payments)
    {
        _payments = payments;
        _gridPayments.DataSource = payments.ToList();
        UiHelper.SetColumn(_gridPayments, nameof(PaymentListItem.PaymentId), "ID", fillWeight: 40, minWidth: 45);
        UiHelper.SetColumn(_gridPayments, nameof(PaymentListItem.PaymentDate), "Date", "yyyy-MM-dd HH:mm", 115);
        UiHelper.SetColumn(_gridPayments, nameof(PaymentListItem.AmountPaid), "Amount", "N2", 90, 75, DataGridViewContentAlignment.MiddleRight);
        UiHelper.SetColumn(_gridPayments, nameof(PaymentListItem.PaymentMethod), "Method", fillWeight: 95);
        UiHelper.SetColumn(_gridPayments, nameof(PaymentListItem.ReferenceNumber), "Reference", fillWeight: 120);
        UiHelper.HideColumns(_gridPayments, nameof(PaymentListItem.BillId));
    }

    private void UpdatePaymentActionsState(BillListItem? bill)
    {
        _btnAddPayment.Enabled = bill is not null && bill.OutstandingBalance > 0m;
        _btnVoidPayment.Enabled = Permissions.CanVoidPayments && bill is not null && bill.PaidAmount > 0m;
        _btnReceipt.Enabled = bill is not null;
    }

    private void ApplyBillHeaders()
    {
        UiHelper.SetColumn(_gridBills, nameof(BillListItem.BillId), "ID", fillWeight: 40, minWidth: 45);
        UiHelper.SetColumn(_gridBills, nameof(BillListItem.BillDate), "Bill Date", "yyyy-MM-dd", 88);
        UiHelper.SetColumn(_gridBills, nameof(BillListItem.PatientName), "Patient", fillWeight: 115);
        UiHelper.SetColumn(_gridBills, nameof(BillListItem.ServiceDescription), "Service", fillWeight: 155);
        UiHelper.SetColumn(_gridBills, nameof(BillListItem.TotalAmount), "Total", "N2", 78, 70, DataGridViewContentAlignment.MiddleRight);
        UiHelper.SetColumn(_gridBills, nameof(BillListItem.PaidAmount), "Paid", "N2", 78, 70, DataGridViewContentAlignment.MiddleRight);
        UiHelper.SetColumn(_gridBills, nameof(BillListItem.OutstandingBalance), "Balance", "N2", 82, 70, DataGridViewContentAlignment.MiddleRight);
        UiHelper.SetColumn(_gridBills, nameof(BillListItem.Status), "Status", fillWeight: 76, minWidth: 72);
        UiHelper.HideColumns(_gridBills, nameof(BillListItem.PatientId));
    }
}
