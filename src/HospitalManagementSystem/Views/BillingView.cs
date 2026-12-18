using HospitalManagementSystem.Forms.Modals;
using HospitalManagementSystem.Models;
using HospitalManagementSystem.Services;
using HospitalManagementSystem.Ui;
using HospitalManagementSystem.Utilities;

namespace HospitalManagementSystem.Views;

public class BillingView : BaseModuleView
{
    private readonly IBillService _service;

    private readonly Panel _listPage = new() { Dock = DockStyle.Fill };
    private readonly Panel _detailPage = new() { Dock = DockStyle.Fill, Visible = false };

    // ----- List page controls -------------------------------------------------
    private readonly TextBox _txtSearch = new();
    private readonly ComboBox _cboFilterStatus = new() { Size = new Size(185, 29) };
    private readonly Label _lblCount = new();
    private readonly DataGridView _gridBills = new();
    private Button _btnAdd = null!;
    private Button _btnRefresh = null!;
    private Button _btnSearch = null!;

    // ----- Detail page controls -----------------------------------------------
    private readonly Label _lblDetailTitle = new();
    private readonly Label _lblDetailStatusBadge = new();
    private readonly Label _lblDetailMeta = new();
    private Panel _billHeaderAccentBar = null!;

    private readonly Label _lblKpiTotal = new();
    private readonly Label _lblKpiTotalSub = new();
    private readonly Label _lblKpiPaid = new();
    private readonly Label _lblKpiPaidSub = new();
    private readonly Label _lblKpiBalance = new();
    private readonly Label _lblKpiBalanceSub = new();
    private Panel _balanceAccentBar = null!;

    private readonly Label _lblPaymentsHeader = new();
    private readonly DataGridView _gridPayments = new();
    private readonly Button _btnAddPayment = UiHelper.CreatePrimaryButton("+ Add Payment", 132, 30);
    private readonly Button _btnBack = UiHelper.CreateSecondaryButton("← Back to Bills", 134, 32);
    private readonly Button _btnDetailRefresh = UiHelper.CreateSecondaryButton("Refresh", 88, 32);
    private readonly Button _btnDetailReceipt = UiHelper.CreateSecondaryButton("Export Receipt", 122, 32);
    private readonly Button _btnDetailEdit = UiHelper.CreatePrimaryButton("Edit", 84, 32);
    private readonly Button _btnDetailDelete = UiHelper.CreateDangerButton("Delete", 84, 32);

    private int? _selectedBillId;
    private int? _detailBillId;
    private bool _isBinding;
    private IReadOnlyList<SelectionOption> _patients = Array.Empty<SelectionOption>();
    private IReadOnlyList<BillListItem> _allBills = Array.Empty<BillListItem>();
    private IReadOnlyList<BillListItem> _visibleBills = Array.Empty<BillListItem>();
    private IReadOnlyList<PaymentListItem> _payments = Array.Empty<PaymentListItem>();

    public override string Title => "Billing & Payments";

    public BillingView(IBillService service)
    {
        _service = service;
        BuildListPage();
        BuildDetailPage();
        Controls.Add(_detailPage);
        Controls.Add(_listPage);
    }

    private void BuildListPage()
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

        _btnRefresh = UiHelper.CreateSecondaryButton("Refresh", 88, 32);
        _btnRefresh.Click += async (_, _) => await RefreshGridAsync(_selectedBillId);

        var toolbar = UiHelper.CreateActionToolbar(_btnRefresh, _btnAdd);

        var content = new Panel
        {
            Dock = DockStyle.Fill,
            Padding = new Padding(14, 10, 14, 14),
            BackColor = AppTheme.Background
        };

        UiHelper.ConfigureGrid(_gridBills);
        UiHelper.AttachStatusFormatting(_gridBills, nameof(BillListItem.Status));
        UiHelper.AttachColumnSorting(_gridBills, () => _visibleBills, rows => BindBills(rows, _selectedBillId));
        UiHelper.AttachRowClick<BillListItem>(_gridBills, bill => OpenDetailPageAsync(bill.BillId, refreshBills: false));
        UiHelper.AttachRowActions<BillListItem>(_gridBills, BuildBillRowActions);

        content.Controls.Add(_gridBills);

        _listPage.Controls.Add(content);
        _listPage.Controls.Add(toolbar);
        _listPage.Controls.Add(searchStrip);
    }

    private void BuildDetailPage()
    {
        _btnBack.Click += (_, _) => ShowListPage();
        _btnDetailRefresh.Click += async (_, _) =>
        {
            if (_detailBillId is int billId) await OpenDetailPageAsync(billId);
        };
        _btnDetailReceipt.Click += async (_, _) =>
        {
            if (GetCurrentDetailBill() is { } bill) await ExportReceiptAsync(bill);
        };
        _btnDetailEdit.Click += async (_, _) =>
        {
            if (GetCurrentDetailBill() is { } bill) await OpenEditBillModalAsync(bill);
        };
        _btnDetailDelete.Click += async (_, _) =>
        {
            if (GetCurrentDetailBill() is { } bill) await DeleteBillAsync(bill);
        };

        var detailToolbar = UiHelper.CreateActionToolbar(
            [_btnBack],
            _btnDetailRefresh, _btnDetailReceipt, _btnDetailEdit, _btnDetailDelete);

        var body = new Panel
        {
            Dock = DockStyle.Fill,
            Padding = new Padding(16, 12, 16, 14),
            BackColor = AppTheme.Background
        };

        // ----- Bill Header Card -----------------------------------------------
        var headerCard = new Panel
        {
            Dock = DockStyle.Top,
            Height = 96,
            BackColor = AppTheme.Surface
        };
        _billHeaderAccentBar = new Panel { Dock = DockStyle.Top, Height = 3, BackColor = AppTheme.Primary };

        var titleRow = new Panel
        {
            Dock = DockStyle.Top,
            Height = 48,
            Padding = new Padding(16, 10, 16, 4)
        };

        var titleFlow = new FlowLayoutPanel
        {
            Dock = DockStyle.Left,
            AutoSize = true,
            AutoSizeMode = AutoSizeMode.GrowAndShrink,
            FlowDirection = FlowDirection.LeftToRight,
            WrapContents = false,
            Padding = Padding.Empty,
            Margin = Padding.Empty
        };

        _lblDetailTitle.Font = UiHelper.TitleFont;
        _lblDetailTitle.ForeColor = AppTheme.TextDark;
        _lblDetailTitle.AutoSize = true;
        _lblDetailTitle.Margin = new Padding(0, 0, 12, 0);

        _lblDetailStatusBadge.Font = UiHelper.SmallBoldFont;
        _lblDetailStatusBadge.Padding = new Padding(10, 3, 10, 3);
        _lblDetailStatusBadge.AutoSize = true;
        _lblDetailStatusBadge.Margin = new Padding(0, 6, 0, 0);

        titleFlow.Controls.Add(_lblDetailTitle);
        titleFlow.Controls.Add(_lblDetailStatusBadge);
        titleRow.Controls.Add(titleFlow);

        _lblDetailMeta.Dock = DockStyle.Fill;
        _lblDetailMeta.Font = UiHelper.BodyFont;
        _lblDetailMeta.ForeColor = AppTheme.TextMuted;
        _lblDetailMeta.Padding = new Padding(16, 2, 16, 10);
        _lblDetailMeta.AutoEllipsis = true;

        headerCard.Controls.Add(_lblDetailMeta);
        headerCard.Controls.Add(titleRow);
        headerCard.Controls.Add(_billHeaderAccentBar);

        // ----- 3 Financial KPI Cards ------------------------------------------
        var kpiStrip = new TableLayoutPanel
        {
            Dock = DockStyle.Top,
            Height = 108,
            ColumnCount = 3,
            RowCount = 1,
            Padding = new Padding(0, 10, 0, 10)
        };
        for (var i = 0; i < 3; i++) kpiStrip.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F / 3F));
        kpiStrip.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));

        kpiStrip.Controls.Add(UiHelper.CreateStatCard("Total Amount", _lblKpiTotal, _lblKpiTotalSub, AppTheme.Primary, out _), 0, 0);
        kpiStrip.Controls.Add(UiHelper.CreateStatCard("Paid Amount", _lblKpiPaid, _lblKpiPaidSub, AppTheme.Success, out _), 1, 0);
        kpiStrip.Controls.Add(UiHelper.CreateStatCard("Outstanding Balance", _lblKpiBalance, _lblKpiBalanceSub, AppTheme.Danger, out _balanceAccentBar, rightMargin: 0), 2, 0);

        // ----- Payments Section Card ------------------------------------------
        var paymentsCard = new Panel
        {
            Dock = DockStyle.Fill,
            BackColor = AppTheme.Surface,
            Padding = new Padding(12, 8, 12, 12)
        };

        var paymentsHeaderStrip = new Panel
        {
            Dock = DockStyle.Top,
            Height = 42,
            BackColor = AppTheme.Surface,
            Padding = new Padding(4, 4, 0, 8)
        };

        _lblPaymentsHeader.Text = "Payments";
        _lblPaymentsHeader.Font = UiHelper.SectionFont;
        _lblPaymentsHeader.ForeColor = AppTheme.TextDark;
        _lblPaymentsHeader.Dock = DockStyle.Left;
        _lblPaymentsHeader.AutoSize = true;

        _btnAddPayment.Dock = DockStyle.Right;
        _btnAddPayment.Margin = Padding.Empty;
        _btnAddPayment.Click += async (_, _) =>
        {
            if (GetCurrentDetailBill() is { } bill) await OpenAddPaymentModalAsync(bill);
        };

        paymentsHeaderStrip.Controls.Add(_lblPaymentsHeader);
        paymentsHeaderStrip.Controls.Add(_btnAddPayment);

        UiHelper.ConfigureGrid(_gridPayments, 30);
        UiHelper.AttachColumnSorting(_gridPayments, () => _payments, BindPayments);
        if (Permissions.CanVoidPayments)
        {
            UiHelper.AttachRowActions<PaymentListItem>(_gridPayments, payment =>
            [
                new("Void Payment", () => VoidPaymentAsync(payment), IsDanger: true)
            ]);
        }

        paymentsCard.Controls.Add(_gridPayments);
        paymentsCard.Controls.Add(paymentsHeaderStrip);

        body.Controls.Add(paymentsCard);
        body.Controls.Add(kpiStrip);
        body.Controls.Add(headerCard);

        _detailPage.Controls.Add(body);
        _detailPage.Controls.Add(detailToolbar);
    }

    public override async Task OnActivatedAsync(NavigationRequest? request = null)
    {
        if (request is null)
        {
            ShowListPage();
        }

        await LoadPatientsAsync();
        await RefreshGridAsync();

        if (request?.OpenCreateModal == true || request?.PatientId is not null)
        {
            await OpenAddBillModalAsync(request?.PatientId, request?.PrefillDescription);
        }
    }

    public override void HandleShortcut(Keys keyData)
    {
        if (_detailBillId is int billId)
        {
            if (keyData == Keys.Escape) ShowListPage();
            else if (keyData == Keys.F5) _ = OpenDetailPageAsync(billId);
            return;
        }

        if (keyData == (Keys.Control | Keys.F)) { _txtSearch.Focus(); _txtSearch.SelectAll(); }
        else if (keyData == Keys.F5) _ = RefreshGridAsync(_selectedBillId);
        else if (keyData == (Keys.Control | Keys.N)) _ = OpenAddBillModalAsync();
    }

    private BillListItem? GetCurrentDetailBill()
        => _detailBillId is int id ? _allBills.FirstOrDefault(b => b.BillId == id) : null;

    private void ShowListPage()
    {
        _detailBillId = null;
        _detailPage.Visible = false;
        _listPage.Visible = true;
        _listPage.BringToFront();
    }

    private async Task OpenDetailPageAsync(int billId, bool refreshBills = true)
    {
        await RunBusyAsync(async () =>
        {
            try
            {
                if (refreshBills || _allBills.All(b => b.BillId != billId))
                {
                    _allBills = string.IsNullOrWhiteSpace(_txtSearch.Text)
                        ? await _service.GetAllAsync()
                        : await _service.SearchAsync(_txtSearch.Text);
                    ApplyFilters(billId);
                }

                var bill = _allBills.FirstOrDefault(b => b.BillId == billId);
                if (bill is null)
                {
                    MessageBox.Show(FindForm(), "This bill could not be found.", "Bill Details",
                        MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    ShowListPage();
                    return;
                }

                var payments = await _service.GetPaymentsAsync(billId);
                _selectedBillId = billId;
                _detailBillId = billId;
                ApplyBillDetail(bill, payments);

                _listPage.Visible = false;
                _detailPage.Visible = true;
                _detailPage.BringToFront();
            }
            catch (Exception ex)
            {
                ShowUnexpected(ex);
            }
        }, _btnBack, _btnDetailRefresh, _btnDetailReceipt, _btnDetailEdit, _btnDetailDelete, _btnAddPayment);
    }

    private void ApplyBillDetail(BillListItem bill, IReadOnlyList<PaymentListItem> payments)
    {
        _lblDetailTitle.Text = $"Bill #{bill.BillId} — {bill.PatientName}";
        _lblDetailMeta.Text = $"Service: {bill.ServiceDescription}   ·   Bill Date: {bill.BillDate:yyyy-MM-dd}";

        var (badgeBg, badgeFg) = bill.Status switch
        {
            Bill.StatusPaid => (AppTheme.SuccessLight, AppTheme.Success),
            Bill.StatusPartial => (AppTheme.WarningLight, AppTheme.Warning),
            _ => (AppTheme.DangerLight, AppTheme.Danger)
        };
        _lblDetailStatusBadge.Text = bill.Status.ToUpperInvariant();
        _lblDetailStatusBadge.BackColor = badgeBg;
        _lblDetailStatusBadge.ForeColor = badgeFg;
        _billHeaderAccentBar.BackColor = badgeFg;

        _lblKpiTotal.Text = bill.TotalAmount.ToString("N2");
        _lblKpiTotalSub.Text = $"Billed on {bill.BillDate:yyyy-MM-dd}";

        _lblKpiPaid.Text = bill.PaidAmount.ToString("N2");
        _lblKpiPaidSub.Text = $"{payments.Count} payment(s) recorded";

        var hasBalance = bill.OutstandingBalance > 0m;
        _lblKpiBalance.Text = bill.OutstandingBalance.ToString("N2");
        _lblKpiBalance.ForeColor = hasBalance ? AppTheme.Danger : AppTheme.Success;
        _lblKpiBalanceSub.Text = hasBalance ? "Remaining due" : "Settled in full";
        _balanceAccentBar.BackColor = hasBalance ? AppTheme.Danger : AppTheme.Success;

        _lblPaymentsHeader.Text = $"Payments ({payments.Count})";
        _btnAddPayment.Enabled = hasBalance;
        BindPayments(payments);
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
        }, _btnRefresh, _btnAdd, _btnSearch);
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

    private IReadOnlyList<UiHelper.RowAction> BuildBillRowActions(BillListItem bill) =>
    [
        new("View Details", () => OpenDetailPageAsync(bill.BillId, refreshBills: false)),
        new("Edit", () => OpenEditBillModalAsync(bill), SeparatorBefore: true),
        new("Add Payment", () => OpenAddPaymentModalAsync(bill), Enabled: bill.OutstandingBalance > 0m, SeparatorBefore: true),
        new("Export Receipt", () => ExportReceiptAsync(bill)),
        new("Delete", () => DeleteBillAsync(bill), IsDanger: true, SeparatorBefore: true)
    ];

    private async Task OpenAddBillModalAsync(int? prefillPatientId = null, string? prefillDescription = null)
    {
        using var modal = new BillModalForm(_service, _patients, prefillPatientId: prefillPatientId, prefillDescription: prefillDescription);
        if (modal.ShowDialog(FindForm()) == DialogResult.OK)
        {
            await RefreshGridAsync(modal.SavedBillId);
            if (modal.SavedBillId is int newId)
            {
                await OpenDetailPageAsync(newId, refreshBills: false);
            }
        }
    }

    private async Task OpenEditBillModalAsync(BillListItem bill)
    {
        using var modal = new BillModalForm(_service, _patients, existing: bill);
        if (modal.ShowDialog(FindForm()) == DialogResult.OK)
        {
            await RefreshGridAsync(bill.BillId);
            if (_detailBillId == bill.BillId)
            {
                await OpenDetailPageAsync(bill.BillId, refreshBills: false);
            }
        }
    }

    private async Task DeleteBillAsync(BillListItem bill)
    {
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
                ShowListPage();
                await RefreshGridAsync();
            }
            catch (Exception ex)
            {
                ShowUnexpected(ex);
            }
        }, _btnAdd, _btnRefresh, _btnSearch, _btnDetailDelete);
    }

    private async Task OpenAddPaymentModalAsync(BillListItem bill)
    {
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
            if (_detailBillId == bill.BillId)
            {
                await OpenDetailPageAsync(bill.BillId, refreshBills: false);
            }
        }
    }

    private async Task VoidPaymentAsync(PaymentListItem payment)
    {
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
                if (_detailBillId == payment.BillId)
                {
                    await OpenDetailPageAsync(payment.BillId, refreshBills: false);
                }
            }
            catch (Exception ex)
            {
                ShowUnexpected(ex);
            }
        }, _btnAddPayment, _btnRefresh, _btnDetailRefresh);
    }

    private async Task ExportReceiptAsync(BillListItem bill)
    {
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
                        _selectedBillId = selectBillId;
                        break;
                    }
                }
            }
            else
            {
                _selectedBillId = null;
            }
        }
        finally
        {
            _isBinding = false;
        }

        _lblCount.Text = $"{rows.Count} bill(s)";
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
