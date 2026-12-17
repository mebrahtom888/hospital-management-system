using HospitalManagementSystem.Forms.Modals;
using HospitalManagementSystem.Services;
using HospitalManagementSystem.Ui;
using HospitalManagementSystem.Utilities;

namespace HospitalManagementSystem.Views;

public class AdmissionsView : BaseModuleView
{
    private readonly IAdmissionService _service;

    private readonly TextBox _txtSearch = new();
    private readonly ComboBox _cboFilterStatus = new() { Size = new Size(150, 29) };
    private readonly Label _lblCount = new();
    private readonly DataGridView _grid = new();

    private Button _btnAdd = null!;
    private Button _btnEdit = null!;
    private Button _btnDischarge = null!;
    private Button _btnRefresh = null!;
    private Button _btnSearch = null!;

    private bool _isBinding;
    private IReadOnlyList<SelectionOption> _patients = Array.Empty<SelectionOption>();
    private IReadOnlyList<AdmissionListItem> _allRows = Array.Empty<AdmissionListItem>();
    private IReadOnlyList<AdmissionListItem> _visibleRows = Array.Empty<AdmissionListItem>();

    public override string Title => "Admissions";

    public AdmissionsView(IAdmissionService service)
    {
        _service = service;
        BuildUi();
    }

    private void BuildUi()
    {
        _cboFilterStatus.Items.AddRange(["All Admissions", "Active Only", "Discharged"]);
        _cboFilterStatus.SelectedIndex = 0;
        _cboFilterStatus.SelectedIndexChanged += (_, _) => { if (!_isBinding) ApplyFilters(); };

        var searchStrip = UiHelper.CreateSearchStrip(
            _txtSearch,
            "Search admissions by patient, ward or room...",
            300,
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

        _btnAdd = UiHelper.CreatePrimaryButton("+ Admit Patient", 132, 32);
        _btnAdd.Click += async (_, _) => await OpenAddModalAsync();

        _btnEdit = UiHelper.CreateSecondaryButton("Edit", 80, 32);
        _btnEdit.Click += async (_, _) => await OpenEditModalAsync();

        _btnDischarge = UiHelper.CreateAccentButton("Discharge", 104, 32);
        _btnDischarge.Click += async (_, _) => await OpenDischargeModalAsync();

        _btnRefresh = UiHelper.CreateSecondaryButton("Refresh", 88, 32);
        _btnRefresh.Click += async (_, _) => await RefreshGridAsync();

        var toolbar = UiHelper.CreateActionToolbar(_btnRefresh, _btnAdd, _btnEdit, _btnDischarge);

        var gridHost = new Panel
        {
            Dock = DockStyle.Fill,
            Padding = new Padding(14, 10, 14, 14),
            BackColor = AppTheme.Background
        };

        UiHelper.ConfigureGrid(_grid);
        UiHelper.AttachStatusFormatting(_grid, nameof(AdmissionListItem.Status));
        UiHelper.AttachColumnSorting(_grid, () => _visibleRows, BindRows);
        UiHelper.AttachRowDoubleClick(_grid, () => _ = OpenEditModalAsync());
        _grid.SelectionChanged += (_, _) => UpdateToolbarState();

        gridHost.Controls.Add(_grid);

        Controls.Add(gridHost);
        Controls.Add(toolbar);
        Controls.Add(searchStrip);

        UpdateToolbarState();
    }

    public override async Task OnActivatedAsync(NavigationRequest? request = null)
    {
        await LoadPatientsAsync();
        await RefreshGridAsync();

        if (request?.OpenCreateModal == true || request?.PatientId is not null)
        {
            await OpenAddModalAsync(request?.PatientId);
        }
    }

    public override void HandleShortcut(Keys keyData)
    {
        if (keyData == (Keys.Control | Keys.F)) { _txtSearch.Focus(); _txtSearch.SelectAll(); }
        else if (keyData == Keys.F5) _ = RefreshGridAsync();
        else if (keyData == (Keys.Control | Keys.N)) _ = OpenAddModalAsync();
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

    private async Task RefreshGridAsync()
    {
        await RunBusyAsync(async () =>
        {
            try
            {
                _allRows = await _service.GetAllAsync();
                ApplyFilters();
            }
            catch (Exception ex)
            {
                ShowUnexpected(ex);
            }
        }, _btnRefresh, _btnAdd, _btnEdit, _btnSearch, _btnDischarge);
    }

    private async Task SearchAsync()
    {
        await RunBusyAsync(async () =>
        {
            try
            {
                _allRows = await _service.SearchAsync(_txtSearch.Text);
                ApplyFilters();

                if (_visibleRows.Count == 0 && !string.IsNullOrWhiteSpace(_txtSearch.Text))
                {
                    MessageBox.Show(FindForm(), "No admissions match your search.", "Search",
                        MessageBoxButtons.OK, MessageBoxIcon.Information);
                }
            }
            catch (Exception ex)
            {
                ShowUnexpected(ex);
            }
        }, _btnSearch, _btnRefresh);
    }

    private async Task OpenAddModalAsync(int? prefillPatientId = null)
    {
        using var modal = new AdmissionModalForm(_service, _patients, prefillPatientId: prefillPatientId);
        if (modal.ShowDialog(FindForm()) == DialogResult.OK)
        {
            await RefreshGridAsync();
        }
    }

    private async Task OpenEditModalAsync()
    {
        if (_grid.CurrentRow?.DataBoundItem is not AdmissionListItem admission)
        {
            MessageBox.Show(FindForm(), "Select an admission first.", "Edit",
                MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return;
        }

        using var modal = new AdmissionModalForm(_service, _patients, existing: admission);
        if (modal.ShowDialog(FindForm()) == DialogResult.OK)
        {
            await RefreshGridAsync();
        }
    }

    private async Task OpenDischargeModalAsync()
    {
        if (_grid.CurrentRow?.DataBoundItem is not AdmissionListItem admission || !admission.IsActive)
        {
            MessageBox.Show(FindForm(), "Select an active admission first.", "Discharge",
                MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return;
        }

        using var modal = new DischargeModalForm(_service, admission);
        if (modal.ShowDialog(FindForm()) != DialogResult.OK) return;

        var billNow = MessageBox.Show(FindForm(),
            "Patient discharged successfully.\n\nWould you like to generate a stay bill now?",
            "Generate Stay Bill?", MessageBoxButtons.YesNo, MessageBoxIcon.Question);
        if (billNow == DialogResult.Yes)
        {
            NavigateTo(
                AppSection.Billing,
                admission.PatientId,
                $"Inpatient stay: {admission.Ward}, Room {admission.RoomNumber} ({modal.StayDays} day(s))",
                openCreateModal: true);
            return;
        }

        await RefreshGridAsync();
    }

    private void ApplyFilters()
    {
        IEnumerable<AdmissionListItem> query = _allRows;
        if (_cboFilterStatus.SelectedIndex == 1) query = query.Where(a => a.IsActive);
        else if (_cboFilterStatus.SelectedIndex == 2) query = query.Where(a => !a.IsActive);

        BindRows(query.ToList());
    }

    private void BindRows(IReadOnlyList<AdmissionListItem> rows)
    {
        _visibleRows = rows;
        _isBinding = true;
        try
        {
            _grid.DataSource = rows.ToList();
            ApplyHeaders();
            _grid.ClearSelection();
            _grid.CurrentCell = null;
        }
        finally
        {
            _isBinding = false;
        }

        _lblCount.Text = $"{rows.Count} admission(s)";
        UpdateToolbarState();
    }

    private void UpdateToolbarState()
    {
        var selected = _grid.CurrentRow?.DataBoundItem as AdmissionListItem;
        _btnEdit.Text = selected is not null && !selected.IsActive ? "View" : "Edit";
        _btnDischarge.Enabled = selected is not null && selected.IsActive;
    }

    private void ApplyHeaders()
    {
        UiHelper.SetColumn(_grid, nameof(AdmissionListItem.AdmissionId), "ID", fillWeight: 40, minWidth: 45);
        UiHelper.SetColumn(_grid, nameof(AdmissionListItem.PatientName), "Patient", fillWeight: 120);
        UiHelper.SetColumn(_grid, nameof(AdmissionListItem.AdmissionDate), "Admitted", "yyyy-MM-dd", 90);
        UiHelper.SetColumn(_grid, nameof(AdmissionListItem.DischargeDate), "Discharged", "yyyy-MM-dd", 90);
        UiHelper.SetColumn(_grid, nameof(AdmissionListItem.DaysAdmitted), "Days", "N0", 52, 50, DataGridViewContentAlignment.MiddleCenter);
        UiHelper.SetColumn(_grid, nameof(AdmissionListItem.Ward), "Ward", fillWeight: 100);
        UiHelper.SetColumn(_grid, nameof(AdmissionListItem.RoomNumber), "Room", fillWeight: 68);
        UiHelper.SetColumn(_grid, nameof(AdmissionListItem.Status), "Status", fillWeight: 82, minWidth: 80);
        UiHelper.SetColumn(_grid, nameof(AdmissionListItem.Notes), "Notes", fillWeight: 135);
        UiHelper.HideColumns(_grid, nameof(AdmissionListItem.PatientId), nameof(AdmissionListItem.IsActive));
    }
}
