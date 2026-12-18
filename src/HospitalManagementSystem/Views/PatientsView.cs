using HospitalManagementSystem.Forms.Modals;
using HospitalManagementSystem.Models;
using HospitalManagementSystem.Services;
using HospitalManagementSystem.Ui;
using HospitalManagementSystem.Utilities;

namespace HospitalManagementSystem.Views;

public class PatientsView : BaseModuleView
{
    private readonly IPatientService _service;

    private readonly TextBox _txtSearch = new();
    private readonly Label _lblCount = new();
    private readonly DataGridView _grid = new();

    private readonly Label _lblSummaryHeader = new();
    private readonly Label _lblSummaryStats = new();
    private readonly DataGridView _gridPatientAppts = new();
    private readonly DataGridView _gridPatientAdmissions = new();
    private readonly DataGridView _gridPatientBills = new();
    private readonly Button _btnQuickAppt = UiHelper.CreateSecondaryButton("Book Appointment", 136, 28);
    private readonly Button _btnQuickAdmit = UiHelper.CreateSecondaryButton("Admit Patient", 118, 28);
    private readonly Button _btnQuickBill = UiHelper.CreateSecondaryButton("Create Bill", 104, 28);

    private Button _btnAdd = null!;
    private Button _btnRefresh = null!;
    private Button _btnSearch = null!;

    private int? _selectedId;
    private bool _isBinding;
    private int? _pendingSummaryPatientId;
    private bool _loadingSummary;
    private Dictionary<int, Patient> _entitiesById = new();
    private IReadOnlyList<PatientGridRow> _rows = Array.Empty<PatientGridRow>();

    public override string Title => "Patients";

    public PatientsView(IPatientService service)
    {
        _service = service;
        BuildUi();
    }

    private void BuildUi()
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

        var split = UiHelper.CreateSplitContainer(
            splitterDistance: 340,
            panel1MinSize: 180,
            panel2MinSize: 180,
            orientation: Orientation.Horizontal,
            fixedPanel: FixedPanel.None);

        UiHelper.ConfigureGrid(_grid);
        UiHelper.AttachColumnSorting(_grid, () => _rows, rows => BindGridRows(rows, _selectedId));
        UiHelper.AttachRowDoubleClick(_grid, () => _ = OpenEditModalAsync());
        UiHelper.AttachRowActions<PatientGridRow>(_grid, BuildRowActions);
        _grid.SelectionChanged += async (_, _) =>
        {
            if (!_isBinding) await OnSelectionChangedAsync();
        };

        split.Panel1.Controls.Add(_grid);
        split.Panel2.Controls.Add(BuildSummaryPanel());
        content.Controls.Add(split);

        Controls.Add(content);
        Controls.Add(toolbar);
        Controls.Add(searchStrip);

        ClearSummaryPanel();
    }

    private Panel BuildSummaryPanel()
    {
        var panel = new Panel
        {
            Dock = DockStyle.Fill,
            BackColor = AppTheme.Surface,
            Padding = new Padding(12, 8, 12, 8)
        };

        var topStrip = new Panel { Dock = DockStyle.Top, Height = 36 };
        _lblSummaryHeader.Text = "Select a patient to view history";
        _lblSummaryHeader.Font = UiHelper.SectionFont;
        _lblSummaryHeader.ForeColor = AppTheme.TextDark;
        _lblSummaryHeader.AutoSize = true;
        _lblSummaryHeader.Location = new Point(0, 6);

        var quickFlow = new FlowLayoutPanel
        {
            Dock = DockStyle.Right,
            Width = 385,
            FlowDirection = FlowDirection.RightToLeft,
            WrapContents = false,
            Padding = new Padding(0, 2, 0, 2)
        };
        _btnQuickBill.Click += (_, _) => { if (_selectedId is int id) NavigateTo(AppSection.Billing, id, openCreateModal: true); };
        _btnQuickAdmit.Click += (_, _) => { if (_selectedId is int id) NavigateTo(AppSection.Admissions, id, openCreateModal: true); };
        _btnQuickAppt.Click += (_, _) => { if (_selectedId is int id) NavigateTo(AppSection.Appointments, id, openCreateModal: true); };
        quickFlow.Controls.AddRange([_btnQuickBill, _btnQuickAdmit, _btnQuickAppt]);

        topStrip.Controls.Add(_lblSummaryHeader);
        topStrip.Controls.Add(quickFlow);

        _lblSummaryStats.Dock = DockStyle.Top;
        _lblSummaryStats.Height = 24;
        _lblSummaryStats.Font = UiHelper.SmallBoldFont;
        _lblSummaryStats.ForeColor = AppTheme.Primary;

        var tabs = new TabControl { Dock = DockStyle.Fill, Font = UiHelper.SmallFont };

        UiHelper.ConfigureGrid(_gridPatientAppts, 26);
        UiHelper.AttachStatusFormatting(_gridPatientAppts, nameof(PatientAppointmentDto.Status));
        var tabAppts = new TabPage("Appointments");
        tabAppts.Controls.Add(_gridPatientAppts);

        UiHelper.ConfigureGrid(_gridPatientAdmissions, 26);
        UiHelper.AttachStatusFormatting(_gridPatientAdmissions, nameof(PatientAdmissionDto.Status));
        var tabAdmissions = new TabPage("Admissions");
        tabAdmissions.Controls.Add(_gridPatientAdmissions);

        UiHelper.ConfigureGrid(_gridPatientBills, 26);
        UiHelper.AttachStatusFormatting(_gridPatientBills, nameof(PatientBillDto.Status));
        var tabBills = new TabPage("Billing");
        tabBills.Controls.Add(_gridPatientBills);

        tabs.TabPages.AddRange([tabAppts, tabAdmissions, tabBills]);

        panel.Controls.Add(tabs);
        panel.Controls.Add(_lblSummaryStats);
        panel.Controls.Add(topStrip);
        return panel;
    }

    public override async Task OnActivatedAsync(NavigationRequest? request = null)
    {
        await RefreshGridAsync(request?.PatientId);
        if (request?.OpenCreateModal == true)
        {
            await OpenAddModalAsync();
        }
    }

    public override void HandleShortcut(Keys keyData)
    {
        if (keyData == (Keys.Control | Keys.F)) { _txtSearch.Focus(); _txtSearch.SelectAll(); }
        else if (keyData == Keys.F5) _ = RefreshGridAsync(_selectedId);
        else if (keyData == (Keys.Control | Keys.N)) _ = OpenAddModalAsync();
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
            new("Edit", () => OpenEditModalAsync(row)),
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
        }
    }

    private async Task OpenEditModalAsync(PatientGridRow? target = null)
    {
        var row = target ?? _grid.CurrentRow?.DataBoundItem as PatientGridRow;
        if (row is null || !_entitiesById.TryGetValue(row.PatientId, out var entity))
        {
            MessageBox.Show(FindForm(), "Select a patient first.", "Edit",
                MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return;
        }

        using var modal = new PatientModalForm(_service, entity);
        if (modal.ShowDialog(FindForm()) == DialogResult.OK)
        {
            await RefreshGridAsync(row.PatientId);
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
                ClearSummaryPanel();
                await RefreshGridAsync();
            }
            catch (Exception ex)
            {
                ShowUnexpected(ex);
            }
        }, _btnAdd, _btnRefresh, _btnSearch);
    }

    private void BindPatients(IReadOnlyList<Patient> patients, int? selectPatientId = null)
    {
        var gridRows = patients.Select(PatientGridRow.FromEntity).ToList();
        BindGridRows(gridRows, selectPatientId);
    }

    private void BindGridRows(IReadOnlyList<PatientGridRow> rows, int? selectPatientId)
    {
        _rows = rows;
        _isBinding = true;
        try
        {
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
                        break;
                    }
                }
            }
        }
        finally
        {
            _isBinding = false;
        }

        _lblCount.Text = $"{rows.Count} patient(s)";

        if (selectPatientId is not null)
        {
            _ = OnSelectionChangedAsync();
        }
        else
        {
            _selectedId = null;
            ClearSummaryPanel();
        }
    }

    private async Task OnSelectionChangedAsync()
    {
        if (_grid.CurrentRow?.DataBoundItem is not PatientGridRow row)
        {
            _selectedId = null;
            ClearSummaryPanel();
            return;
        }

        _selectedId = row.PatientId;
        await QueueLoadSummaryAsync(row.PatientId, row.FullName);
    }

    private async Task QueueLoadSummaryAsync(int patientId, string patientName)
    {
        _pendingSummaryPatientId = patientId;
        if (_loadingSummary) return;

        _loadingSummary = true;
        try
        {
            while (_pendingSummaryPatientId is int nextId)
            {
                _pendingSummaryPatientId = null;
                var summary = await _service.GetSummaryAsync(nextId);
                if (_pendingSummaryPatientId is not null) continue;

                ApplySummary(patientName, summary);
            }
        }
        catch (Exception ex)
        {
            ShowUnexpected(ex);
        }
        finally
        {
            _loadingSummary = false;
        }
    }

    private void ApplySummary(string patientName, PatientSummaryDto? summary)
    {
        if (summary is null)
        {
            ClearSummaryPanel();
            return;
        }

        _lblSummaryHeader.Text = $"{patientName} (#{summary.PatientId})";
        var admText = summary.HasActiveAdmission
            ? $"Admitted: {summary.ActiveWardRoom}"
            : $"{summary.TotalAdmissions} past admission(s)";
        _lblSummaryStats.Text =
            $"Appointments: {summary.TotalAppointments} ({summary.ScheduledAppointments} scheduled)  ·  " +
            $"Stay: {admText}  ·  Bills: {summary.TotalBills}  ·  " +
            $"Billed: {summary.TotalBilled:N2}  ·  Paid: {summary.TotalPaid:N2}  ·  Outstanding: {summary.OutstandingBalance:N2}";

        _btnQuickAppt.Enabled = _btnQuickAdmit.Enabled = _btnQuickBill.Enabled = true;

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

    private void ClearSummaryPanel()
    {
        _lblSummaryHeader.Text = "Select a patient to view history";
        _lblSummaryStats.Text = string.Empty;
        _gridPatientAppts.DataSource = null;
        _gridPatientAdmissions.DataSource = null;
        _gridPatientBills.DataSource = null;
        _btnQuickAppt.Enabled = _btnQuickAdmit.Enabled = _btnQuickBill.Enabled = false;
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
