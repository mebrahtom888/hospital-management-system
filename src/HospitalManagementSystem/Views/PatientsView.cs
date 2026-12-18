using HospitalManagementSystem.Forms.Modals;
using HospitalManagementSystem.Models;
using HospitalManagementSystem.Services;
using HospitalManagementSystem.Ui;
using HospitalManagementSystem.Utilities;

namespace HospitalManagementSystem.Views;

public class PatientsView : BaseModuleView
{
    private readonly IPatientService _service;

    private readonly Panel _listPage = new() { Dock = DockStyle.Fill };
    private readonly Panel _detailPage = new() { Dock = DockStyle.Fill, Visible = false };

    // ----- List page controls -------------------------------------------------
    private readonly TextBox _txtSearch = new();
    private readonly Label _lblCount = new();
    private readonly DataGridView _grid = new();
    private Button _btnAdd = null!;
    private Button _btnRefresh = null!;
    private Button _btnSearch = null!;

    // ----- Detail page controls -----------------------------------------------
    private readonly Label _lblDetailName = new();
    private readonly Label _lblDetailIdBadge = new();
    private readonly Label _lblMetaGender = new();
    private readonly Label _lblMetaDob = new();
    private readonly Label _lblMetaPhone = new();
    private readonly Label _lblMetaAddress = new();
    private readonly Label _lblMetaRegistered = new();

    private readonly Label _lblKpiAppts = new();
    private readonly Label _lblKpiApptsSub = new();
    private readonly Label _lblKpiAdmissions = new();
    private readonly Label _lblKpiAdmissionsSub = new();
    private readonly Label _lblKpiBilled = new();
    private readonly Label _lblKpiBilledSub = new();
    private readonly Label _lblKpiBalance = new();
    private readonly Label _lblKpiBalanceSub = new();
    private Panel _balanceAccentBar = null!;

    private readonly TabControl _detailTabs = new() { Dock = DockStyle.Fill, Font = UiHelper.BodyFont };
    private readonly TabPage _tabAppts = new("Appointments");
    private readonly TabPage _tabAdmissions = new("Admissions");
    private readonly TabPage _tabBills = new("Billing");
    private readonly DataGridView _gridPatientAppts = new();
    private readonly DataGridView _gridPatientAdmissions = new();
    private readonly DataGridView _gridPatientBills = new();

    private readonly Button _btnBack = UiHelper.CreateSecondaryButton("← Back to Patients", 148, 32);
    private readonly Button _btnDetailRefresh = UiHelper.CreateSecondaryButton("Refresh", 88, 32);
    private readonly Button _btnDetailEdit = UiHelper.CreatePrimaryButton("Edit", 84, 32);
    private readonly Button _btnDetailDelete = UiHelper.CreateDangerButton("Delete", 84, 32);
    private readonly Button _btnQuickAppt = UiHelper.CreateAccentButton("+ Book Appointment", 150, 30);
    private readonly Button _btnQuickAdmit = UiHelper.CreateSecondaryButton("+ Admit Patient", 126, 30);
    private readonly Button _btnQuickBill = UiHelper.CreateSecondaryButton("+ Create Bill", 112, 30);

    private int? _selectedId;
    private int? _detailPatientId;
    private Dictionary<int, Patient> _entitiesById = new();
    private IReadOnlyList<PatientGridRow> _rows = Array.Empty<PatientGridRow>();

    public override string Title => "Patients";

    public PatientsView(IPatientService service)
    {
        _service = service;
        BuildListPage();
        BuildDetailPage();
        Controls.Add(_detailPage);
        Controls.Add(_listPage);
    }

    private void BuildListPage()
    {
        var searchStrip = UiHelper.CreateSearchStrip(
            _txtSearch,
            "Search patients by ID, name or phone...",
            320,
            _lblCount,
            SearchAsync,
            async () =>
            {
                _txtSearch.Clear();
                await RefreshGridAsync();
            },
            out _btnSearch);

        _btnAdd = UiHelper.CreatePrimaryButton("+ Register Patient", 142, 32);
        _btnAdd.Click += async (_, _) => await OpenAddModalAsync();

        _btnRefresh = UiHelper.CreateSecondaryButton("Refresh", 88, 32);
        _btnRefresh.Click += async (_, _) => await RefreshGridAsync(_selectedId);

        var toolbar = UiHelper.CreateActionToolbar(_btnRefresh, _btnAdd);

        var content = new Panel
        {
            Dock = DockStyle.Fill,
            Padding = new Padding(14, 10, 14, 14),
            BackColor = AppTheme.Background
        };

        UiHelper.ConfigureGrid(_grid);
        UiHelper.AttachColumnSorting(_grid, () => _rows, rows => BindGridRows(rows, _selectedId));
        UiHelper.AttachRowClick<PatientGridRow>(_grid, row => OpenDetailPageAsync(row.PatientId));
        UiHelper.AttachRowActions<PatientGridRow>(_grid, BuildRowActions);

        content.Controls.Add(_grid);

        _listPage.Controls.Add(content);
        _listPage.Controls.Add(toolbar);
        _listPage.Controls.Add(searchStrip);
    }

    private void BuildDetailPage()
    {
        _btnBack.Click += (_, _) => ShowListPage();
        _btnDetailRefresh.Click += async (_, _) =>
        {
            if (_detailPatientId is int pid) await OpenDetailPageAsync(pid, preserveTab: true);
        };
        _btnDetailEdit.Click += async (_, _) =>
        {
            if (_detailPatientId is int pid && _entitiesById.TryGetValue(pid, out var entity))
            {
                await OpenEditModalAsync(PatientGridRow.FromEntity(entity));
            }
        };
        _btnDetailDelete.Visible = Permissions.CanDeletePatients;
        _btnDetailDelete.Click += async (_, _) =>
        {
            if (_detailPatientId is int pid && _entitiesById.TryGetValue(pid, out var entity))
            {
                await DeletePatientAsync(PatientGridRow.FromEntity(entity));
            }
        };

        var detailToolbar = Permissions.CanDeletePatients
            ? UiHelper.CreateActionToolbar([_btnBack], _btnDetailRefresh, _btnDetailEdit, _btnDetailDelete)
            : UiHelper.CreateActionToolbar([_btnBack], _btnDetailRefresh, _btnDetailEdit);

        var body = new Panel
        {
            Dock = DockStyle.Fill,
            Padding = new Padding(16, 12, 16, 14),
            BackColor = AppTheme.Background
        };

        // ----- Patient Profile Card -------------------------------------------
        var profileCard = new Panel
        {
            Dock = DockStyle.Top,
            Height = 122,
            BackColor = AppTheme.Surface
        };
        var accentTop = new Panel { Dock = DockStyle.Top, Height = 3, BackColor = AppTheme.Primary };

        var headerRow = new Panel
        {
            Dock = DockStyle.Top,
            Height = 52,
            Padding = new Padding(16, 10, 16, 6)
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

        _lblDetailName.Font = UiHelper.TitleFont;
        _lblDetailName.ForeColor = AppTheme.TextDark;
        _lblDetailName.AutoSize = true;
        _lblDetailName.Margin = new Padding(0, 0, 10, 0);

        _lblDetailIdBadge.Font = UiHelper.SmallBoldFont;
        _lblDetailIdBadge.ForeColor = AppTheme.Primary;
        _lblDetailIdBadge.BackColor = AppTheme.PrimaryLight;
        _lblDetailIdBadge.Padding = new Padding(8, 3, 8, 3);
        _lblDetailIdBadge.AutoSize = true;
        _lblDetailIdBadge.Margin = new Padding(0, 6, 0, 0);

        titleFlow.Controls.Add(_lblDetailName);
        titleFlow.Controls.Add(_lblDetailIdBadge);

        var quickFlow = new FlowLayoutPanel
        {
            Dock = DockStyle.Right,
            AutoSize = true,
            AutoSizeMode = AutoSizeMode.GrowAndShrink,
            FlowDirection = FlowDirection.LeftToRight,
            WrapContents = false,
            Padding = new Padding(0, 2, 0, 0),
            Margin = Padding.Empty
        };
        _btnQuickAppt.Margin = new Padding(0, 0, 8, 0);
        _btnQuickAdmit.Margin = new Padding(0, 0, 8, 0);
        _btnQuickBill.Margin = Padding.Empty;
        _btnQuickAppt.Click += (_, _) => { if (_detailPatientId is int id) NavigateTo(AppSection.Appointments, id, openCreateModal: true); };
        _btnQuickAdmit.Click += (_, _) => { if (_detailPatientId is int id) NavigateTo(AppSection.Admissions, id, openCreateModal: true); };
        _btnQuickBill.Click += (_, _) => { if (_detailPatientId is int id) NavigateTo(AppSection.Billing, id, openCreateModal: true); };
        quickFlow.Controls.AddRange([_btnQuickAppt, _btnQuickAdmit, _btnQuickBill]);

        headerRow.Controls.Add(titleFlow);
        headerRow.Controls.Add(quickFlow);

        var metaGrid = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 5,
            RowCount = 1,
            Padding = new Padding(16, 4, 16, 10)
        };
        metaGrid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 12F));
        metaGrid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 20F));
        metaGrid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 18F));
        metaGrid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 30F));
        metaGrid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 20F));
        metaGrid.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));

        metaGrid.Controls.Add(CreateMetaField("GENDER", _lblMetaGender), 0, 0);
        metaGrid.Controls.Add(CreateMetaField("DATE OF BIRTH", _lblMetaDob), 1, 0);
        metaGrid.Controls.Add(CreateMetaField("PHONE", _lblMetaPhone), 2, 0);
        metaGrid.Controls.Add(CreateMetaField("ADDRESS", _lblMetaAddress), 3, 0);
        metaGrid.Controls.Add(CreateMetaField("REGISTERED", _lblMetaRegistered), 4, 0);

        profileCard.Controls.Add(metaGrid);
        profileCard.Controls.Add(headerRow);
        profileCard.Controls.Add(accentTop);

        // ----- 4 KPI Cards ----------------------------------------------------
        var kpiStrip = new TableLayoutPanel
        {
            Dock = DockStyle.Top,
            Height = 108,
            ColumnCount = 4,
            RowCount = 1,
            Padding = new Padding(0, 10, 0, 10)
        };
        for (var i = 0; i < 4; i++) kpiStrip.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 25F));
        kpiStrip.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));

        kpiStrip.Controls.Add(UiHelper.CreateStatCard("Appointments", _lblKpiAppts, _lblKpiApptsSub, AppTheme.Info, out _), 0, 0);
        kpiStrip.Controls.Add(UiHelper.CreateStatCard("Admissions", _lblKpiAdmissions, _lblKpiAdmissionsSub, AppTheme.Warning, out _), 1, 0);
        kpiStrip.Controls.Add(UiHelper.CreateStatCard("Total Billed", _lblKpiBilled, _lblKpiBilledSub, AppTheme.Primary, out _), 2, 0);
        kpiStrip.Controls.Add(UiHelper.CreateStatCard("Outstanding Balance", _lblKpiBalance, _lblKpiBalanceSub, AppTheme.Danger, out _balanceAccentBar, rightMargin: 0), 3, 0);

        // ----- History Tabs ---------------------------------------------------
        var historyCard = new Panel
        {
            Dock = DockStyle.Fill,
            BackColor = AppTheme.Surface,
            Padding = new Padding(12, 8, 12, 12)
        };

        UiHelper.ConfigureGrid(_gridPatientAppts, 28);
        UiHelper.AttachStatusFormatting(_gridPatientAppts, nameof(PatientAppointmentDto.Status));
        _tabAppts.Controls.Add(_gridPatientAppts);

        UiHelper.ConfigureGrid(_gridPatientAdmissions, 28);
        UiHelper.AttachStatusFormatting(_gridPatientAdmissions, nameof(PatientAdmissionDto.Status));
        _tabAdmissions.Controls.Add(_gridPatientAdmissions);

        UiHelper.ConfigureGrid(_gridPatientBills, 28);
        UiHelper.AttachStatusFormatting(_gridPatientBills, nameof(PatientBillDto.Status));
        _tabBills.Controls.Add(_gridPatientBills);

        _detailTabs.TabPages.AddRange([_tabAppts, _tabAdmissions, _tabBills]);
        historyCard.Controls.Add(_detailTabs);

        body.Controls.Add(historyCard);
        body.Controls.Add(kpiStrip);
        body.Controls.Add(profileCard);

        _detailPage.Controls.Add(body);
        _detailPage.Controls.Add(detailToolbar);
    }

    private static Panel CreateMetaField(string caption, Label valueLabel)
    {
        var panel = new Panel { Dock = DockStyle.Fill, Margin = Padding.Empty };
        var lblCap = new Label
        {
            Text = caption,
            Font = new Font("Segoe UI", 7.5F, FontStyle.Bold),
            ForeColor = AppTheme.TextMuted,
            Dock = DockStyle.Top,
            Height = 16
        };
        valueLabel.Font = UiHelper.BodyBoldFont;
        valueLabel.ForeColor = AppTheme.TextDark;
        valueLabel.Dock = DockStyle.Fill;
        valueLabel.AutoEllipsis = true;
        panel.Controls.Add(valueLabel);
        panel.Controls.Add(lblCap);
        return panel;
    }

    public override async Task OnActivatedAsync(NavigationRequest? request = null)
    {
        if (request is null)
        {
            ShowListPage();
        }

        await RefreshGridAsync(request?.PatientId);

        if (request?.OpenCreateModal == true)
        {
            await OpenAddModalAsync();
        }
        else if (request?.PatientId is int pid && _entitiesById.ContainsKey(pid))
        {
            await OpenDetailPageAsync(pid);
        }
    }

    public override void HandleShortcut(Keys keyData)
    {
        if (_detailPatientId is int pid)
        {
            if (keyData == Keys.Escape) ShowListPage();
            else if (keyData == Keys.F5) _ = OpenDetailPageAsync(pid, preserveTab: true);
            return;
        }

        if (keyData == (Keys.Control | Keys.F)) { _txtSearch.Focus(); _txtSearch.SelectAll(); }
        else if (keyData == Keys.F5) _ = RefreshGridAsync(_selectedId);
        else if (keyData == (Keys.Control | Keys.N)) _ = OpenAddModalAsync();
    }

    private void ShowListPage()
    {
        _detailPatientId = null;
        _detailPage.Visible = false;
        _listPage.Visible = true;
        _listPage.BringToFront();
    }

    private async Task OpenDetailPageAsync(int patientId, bool preserveTab = false)
    {
        await RunBusyAsync(async () =>
        {
            try
            {
                if (!_entitiesById.TryGetValue(patientId, out var patient))
                {
                    var all = await _service.GetAllAsync();
                    _entitiesById = all.ToDictionary(p => p.PatientId);
                    if (!_entitiesById.TryGetValue(patientId, out patient))
                    {
                        MessageBox.Show(FindForm(), "This patient could not be found.", "Patient Details",
                            MessageBoxButtons.OK, MessageBoxIcon.Warning);
                        ShowListPage();
                        return;
                    }
                }

                var summary = await _service.GetSummaryAsync(patientId);
                if (summary is null)
                {
                    MessageBox.Show(FindForm(), "Patient summary could not be loaded.", "Patient Details",
                        MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    ShowListPage();
                    return;
                }

                _selectedId = patientId;
                _detailPatientId = patientId;
                ApplyDetail(patient, summary, preserveTab);

                _listPage.Visible = false;
                _detailPage.Visible = true;
                _detailPage.BringToFront();
            }
            catch (Exception ex)
            {
                ShowUnexpected(ex);
            }
        }, _btnBack, _btnDetailRefresh, _btnDetailEdit, _btnDetailDelete);
    }

    private void ApplyDetail(Patient patient, PatientSummaryDto summary, bool preserveTab)
    {
        _lblDetailName.Text = patient.FullName;
        _lblDetailIdBadge.Text = $"ID #{patient.PatientId}";

        var age = CalculateAge(patient.DateOfBirth, DateTime.Today);
        _lblMetaGender.Text = patient.Gender;
        _lblMetaDob.Text = $"{patient.DateOfBirth:yyyy-MM-dd} ({age} yrs)";
        _lblMetaPhone.Text = patient.PhoneNumber;
        _lblMetaAddress.Text = patient.Address;
        _lblMetaRegistered.Text = $"{patient.RegistrationDate:yyyy-MM-dd HH:mm}";

        _lblKpiAppts.Text = summary.TotalAppointments.ToString("N0");
        _lblKpiApptsSub.Text = $"{summary.ScheduledAppointments} scheduled";

        _lblKpiAdmissions.Text = summary.TotalAdmissions.ToString("N0");
        _lblKpiAdmissionsSub.Text = summary.HasActiveAdmission
            ? $"Active: {summary.ActiveWardRoom}"
            : "No active stay";

        _lblKpiBilled.Text = summary.TotalBilled.ToString("N2");
        _lblKpiBilledSub.Text = $"{summary.TotalBills} bill(s)";

        _lblKpiBalance.Text = summary.OutstandingBalance.ToString("N2");
        _lblKpiBalanceSub.Text = $"Paid: {summary.TotalPaid:N2}";
        var hasBalance = summary.OutstandingBalance > 0m;
        _lblKpiBalance.ForeColor = hasBalance ? AppTheme.Danger : AppTheme.Success;
        _balanceAccentBar.BackColor = hasBalance ? AppTheme.Danger : AppTheme.Success;

        _tabAppts.Text = $"Appointments ({summary.RecentAppointments.Count})";
        _tabAdmissions.Text = $"Admissions ({summary.RecentAdmissions.Count})";
        _tabBills.Text = $"Billing ({summary.RecentBills.Count})";

        if (!preserveTab)
        {
            _detailTabs.SelectedIndex = 0;
        }

        _gridPatientAppts.DataSource = summary.RecentAppointments.ToList();
        UiHelper.SetColumn(_gridPatientAppts, nameof(PatientAppointmentDto.AppointmentId), "ID", fillWeight: 40, minWidth: 45);
        UiHelper.SetColumn(_gridPatientAppts, nameof(PatientAppointmentDto.AppointmentDateTime), "Date / Time", "yyyy-MM-dd HH:mm", 110);
        UiHelper.SetColumn(_gridPatientAppts, nameof(PatientAppointmentDto.DoctorName), "Doctor", fillWeight: 120);
        UiHelper.SetColumn(_gridPatientAppts, nameof(PatientAppointmentDto.Status), "Status", fillWeight: 80);
        UiHelper.SetColumn(_gridPatientAppts, nameof(PatientAppointmentDto.Notes), "Notes", fillWeight: 140);

        _gridPatientAdmissions.DataSource = summary.RecentAdmissions.ToList();
        UiHelper.SetColumn(_gridPatientAdmissions, nameof(PatientAdmissionDto.AdmissionId), "ID", fillWeight: 40, minWidth: 45);
        UiHelper.SetColumn(_gridPatientAdmissions, nameof(PatientAdmissionDto.AdmissionDate), "Admitted", "yyyy-MM-dd", 90);
        UiHelper.SetColumn(_gridPatientAdmissions, nameof(PatientAdmissionDto.DischargeDate), "Discharged", "yyyy-MM-dd", 90);
        UiHelper.SetColumn(_gridPatientAdmissions, nameof(PatientAdmissionDto.Ward), "Ward", fillWeight: 100);
        UiHelper.SetColumn(_gridPatientAdmissions, nameof(PatientAdmissionDto.RoomNumber), "Room", fillWeight: 70);
        UiHelper.SetColumn(_gridPatientAdmissions, nameof(PatientAdmissionDto.Status), "Status", fillWeight: 80);

        _gridPatientBills.DataSource = summary.RecentBills.ToList();
        UiHelper.SetColumn(_gridPatientBills, nameof(PatientBillDto.BillId), "ID", fillWeight: 40, minWidth: 45);
        UiHelper.SetColumn(_gridPatientBills, nameof(PatientBillDto.BillDate), "Date", "yyyy-MM-dd", 85);
        UiHelper.SetColumn(_gridPatientBills, nameof(PatientBillDto.ServiceDescription), "Service", fillWeight: 140);
        UiHelper.SetColumn(_gridPatientBills, nameof(PatientBillDto.TotalAmount), "Total", "N2", 75, 65, DataGridViewContentAlignment.MiddleRight);
        UiHelper.SetColumn(_gridPatientBills, nameof(PatientBillDto.PaidAmount), "Paid", "N2", 75, 65, DataGridViewContentAlignment.MiddleRight);
        UiHelper.SetColumn(_gridPatientBills, nameof(PatientBillDto.OutstandingBalance), "Balance", "N2", 75, 65, DataGridViewContentAlignment.MiddleRight);
        UiHelper.SetColumn(_gridPatientBills, nameof(PatientBillDto.Status), "Status", fillWeight: 75);
    }

    private async Task RefreshGridAsync(int? selectPatientId = null)
    {
        await RunBusyAsync(async () =>
        {
            try
            {
                var patients = await _service.GetAllAsync();
                _entitiesById = patients.ToDictionary(p => p.PatientId);
                BindPatients(patients, selectPatientId);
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
                var patients = await _service.SearchAsync(_txtSearch.Text);
                _entitiesById = patients.ToDictionary(p => p.PatientId);
                BindPatients(patients);

                if (patients.Count == 0 && !string.IsNullOrWhiteSpace(_txtSearch.Text))
                {
                    MessageBox.Show(FindForm(), "No patients match your search.", "Search",
                        MessageBoxButtons.OK, MessageBoxIcon.Information);
                }
            }
            catch (Exception ex)
            {
                ShowUnexpected(ex);
            }
        }, _btnSearch, _btnRefresh);
    }

    private IReadOnlyList<UiHelper.RowAction> BuildRowActions(PatientGridRow row)
    {
        var actions = new List<UiHelper.RowAction>
        {
            new("View Details", () => OpenDetailPageAsync(row.PatientId)),
            new("Edit", () => OpenEditModalAsync(row), SeparatorBefore: true),
            new("Book Appointment", () => { NavigateTo(AppSection.Appointments, row.PatientId, openCreateModal: true); return Task.CompletedTask; }, SeparatorBefore: true),
            new("Admit Patient", () => { NavigateTo(AppSection.Admissions, row.PatientId, openCreateModal: true); return Task.CompletedTask; }),
            new("Create Bill", () => { NavigateTo(AppSection.Billing, row.PatientId, openCreateModal: true); return Task.CompletedTask; })
        };

        if (Permissions.CanDeletePatients)
        {
            actions.Add(new("Delete", () => DeletePatientAsync(row), IsDanger: true, SeparatorBefore: true));
        }

        return actions;
    }

    private async Task OpenAddModalAsync()
    {
        using var modal = new PatientModalForm(_service);
        if (modal.ShowDialog(FindForm()) == DialogResult.OK)
        {
            await RefreshGridAsync(modal.SavedPatientId);
            if (modal.SavedPatientId is int newId)
            {
                await OpenDetailPageAsync(newId);
            }
        }
    }

    private async Task OpenEditModalAsync(PatientGridRow row)
    {
        if (!_entitiesById.TryGetValue(row.PatientId, out var entity))
        {
            MessageBox.Show(FindForm(), "Select a patient first.", "Edit",
                MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return;
        }

        using var modal = new PatientModalForm(_service, entity);
        if (modal.ShowDialog(FindForm()) == DialogResult.OK)
        {
            await RefreshGridAsync(row.PatientId);
            if (_detailPatientId == row.PatientId)
            {
                await OpenDetailPageAsync(row.PatientId, preserveTab: true);
            }
        }
    }

    private async Task DeletePatientAsync(PatientGridRow patient)
    {
        var confirm = MessageBox.Show(FindForm(),
            $"Delete patient '{patient.FullName}' (ID {patient.PatientId})?\n\nThis cannot be undone.",
            "Confirm Delete", MessageBoxButtons.YesNo, MessageBoxIcon.Warning);
        if (confirm != DialogResult.Yes) return;

        await RunBusyAsync(async () =>
        {
            try
            {
                var result = await _service.DeleteAsync(patient.PatientId);
                if (!result.Success)
                {
                    MessageBox.Show(FindForm(), result.ErrorMessage, "Cannot Delete",
                        MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return;
                }

                _selectedId = null;
                ShowListPage();
                await RefreshGridAsync();
            }
            catch (Exception ex)
            {
                ShowUnexpected(ex);
            }
        }, _btnAdd, _btnRefresh, _btnSearch, _btnDetailDelete);
    }

    private void BindPatients(IReadOnlyList<Patient> patients, int? selectPatientId = null)
    {
        var gridRows = patients.Select(PatientGridRow.FromEntity).ToList();
        BindGridRows(gridRows, selectPatientId);
    }

    private void BindGridRows(IReadOnlyList<PatientGridRow> rows, int? selectPatientId)
    {
        _rows = rows;
        _grid.DataSource = rows.ToList();
        ApplyHeaders();
        _grid.ClearSelection();
        _grid.CurrentCell = null;

        if (selectPatientId is not null)
        {
            foreach (DataGridViewRow r in _grid.Rows)
            {
                if (r.DataBoundItem is PatientGridRow item && item.PatientId == selectPatientId.Value)
                {
                    r.Selected = true;
                    _grid.CurrentCell = r.Cells[nameof(PatientGridRow.FullName)];
                    _selectedId = selectPatientId;
                    break;
                }
            }
        }
        else
        {
            _selectedId = null;
        }

        _lblCount.Text = $"{rows.Count} patient(s)";
    }

    private static int CalculateAge(DateTime dob, DateTime today)
    {
        var age = today.Year - dob.Year;
        if (dob.Date > today.AddYears(-age)) age--;
        return Math.Max(0, age);
    }

    private void ApplyHeaders()
    {
        UiHelper.SetColumn(_grid, nameof(PatientGridRow.PatientId), "ID", fillWeight: 42, minWidth: 45);
        UiHelper.SetColumn(_grid, nameof(PatientGridRow.FullName), "Full Name", fillWeight: 130);
        UiHelper.SetColumn(_grid, nameof(PatientGridRow.Gender), "Gender", fillWeight: 65);
        UiHelper.SetColumn(_grid, nameof(PatientGridRow.DateOfBirth), "Date of Birth", "yyyy-MM-dd", 90);
        UiHelper.SetColumn(_grid, nameof(PatientGridRow.Age), "Age", "N0", 48, 48, DataGridViewContentAlignment.MiddleCenter);
        UiHelper.SetColumn(_grid, nameof(PatientGridRow.PhoneNumber), "Phone", fillWeight: 95);
        UiHelper.SetColumn(_grid, nameof(PatientGridRow.Address), "Address", fillWeight: 145);
        UiHelper.SetColumn(_grid, nameof(PatientGridRow.RegistrationDate), "Registered", "yyyy-MM-dd HH:mm", 110);
    }

    private sealed record PatientGridRow(
        int PatientId,
        string FullName,
        string Gender,
        DateTime DateOfBirth,
        int Age,
        string PhoneNumber,
        string Address,
        DateTime RegistrationDate)
    {
        public static PatientGridRow FromEntity(Patient p) => new(
            p.PatientId,
            p.FullName,
            p.Gender,
            p.DateOfBirth,
            CalculateAge(p.DateOfBirth, DateTime.Today),
            p.PhoneNumber,
            p.Address,
            p.RegistrationDate);
    }
}
