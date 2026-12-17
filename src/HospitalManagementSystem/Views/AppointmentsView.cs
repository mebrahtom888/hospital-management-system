using HospitalManagementSystem.Forms.Modals;
using HospitalManagementSystem.Models;
using HospitalManagementSystem.Services;
using HospitalManagementSystem.Ui;
using HospitalManagementSystem.Utilities;

namespace HospitalManagementSystem.Views;

public class AppointmentsView : BaseModuleView
{
    private readonly IAppointmentService _service;

    private readonly TextBox _txtSearch = new();
    private readonly ComboBox _cboFilterDoctor = new() { Size = new Size(170, 29) };
    private readonly ComboBox _cboFilterStatus = new() { Size = new Size(128, 29) };
    private readonly ComboBox _cboFilterDate = new() { Size = new Size(116, 29) };
    private readonly Label _lblCount = new();
    private readonly DataGridView _grid = new();

    private Button _btnAdd = null!;
    private Button _btnEdit = null!;
    private Button _btnComplete = null!;
    private Button _btnMarkCancelled = null!;
    private Button _btnRefresh = null!;
    private Button _btnSearch = null!;

    private bool _isBinding;
    private IReadOnlyList<SelectionOption> _patients = Array.Empty<SelectionOption>();
    private IReadOnlyList<SelectionOption> _doctors = Array.Empty<SelectionOption>();
    private IReadOnlyList<AppointmentListItem> _allRows = Array.Empty<AppointmentListItem>();
    private IReadOnlyList<AppointmentListItem> _visibleRows = Array.Empty<AppointmentListItem>();

    public override string Title => "Appointments";

    public AppointmentsView(IAppointmentService service)
    {
        _service = service;
        BuildUi();
    }

    private void BuildUi()
    {
        _cboFilterDoctor.SelectedIndexChanged += (_, _) => { if (!_isBinding) ApplyFilters(); };

        _cboFilterStatus.Items.AddRange(["All Statuses", Appointment.StatusScheduled, Appointment.StatusCompleted, Appointment.StatusCancelled]);
        _cboFilterStatus.SelectedIndex = 0;
        _cboFilterStatus.SelectedIndexChanged += (_, _) => { if (!_isBinding) ApplyFilters(); };

        _cboFilterDate.Items.AddRange(["All Dates", "Today", "Upcoming"]);
        _cboFilterDate.SelectedIndex = 0;
        _cboFilterDate.SelectedIndexChanged += (_, _) => { if (!_isBinding) ApplyFilters(); };

        var searchStrip = UiHelper.CreateSearchStrip(
            _txtSearch,
            "Search appointments by patient, doctor or notes...",
            260,
            _lblCount,
            SearchAsync,
            async () =>
            {
                _txtSearch.Clear();
                _isBinding = true;
                if (_cboFilterDoctor.Items.Count > 0) _cboFilterDoctor.SelectedIndex = 0;
                _cboFilterStatus.SelectedIndex = 0;
                _cboFilterDate.SelectedIndex = 0;
                _isBinding = false;
                await RefreshGridAsync();
            },
            out _btnSearch,
            _cboFilterDoctor,
            _cboFilterStatus,
            _cboFilterDate);

        _btnAdd = UiHelper.CreatePrimaryButton("+ Book Appointment", 150, 32);
        _btnAdd.Click += async (_, _) => await OpenAddModalAsync();

        _btnEdit = UiHelper.CreateSecondaryButton("Edit", 80, 32);
        _btnEdit.Click += async (_, _) => await OpenEditModalAsync();

        _btnComplete = UiHelper.CreateButton("Mark Completed", AppTheme.SuccessLight, AppTheme.Success, 130, 32, bold: true);
        _btnComplete.Click += async (_, _) => await ChangeStatusAsync(Appointment.StatusCompleted);

        _btnMarkCancelled = UiHelper.CreateDangerButton("Cancel Appt", 108, 32);
        _btnMarkCancelled.Click += async (_, _) => await ChangeStatusAsync(Appointment.StatusCancelled);

        _btnRefresh = UiHelper.CreateSecondaryButton("Refresh", 88, 32);
        _btnRefresh.Click += async (_, _) => await RefreshGridAsync();

        var toolbar = UiHelper.CreateActionToolbar(_btnRefresh, _btnAdd, _btnEdit, _btnComplete, _btnMarkCancelled);

        var gridHost = new Panel
        {
            Dock = DockStyle.Fill,
            Padding = new Padding(14, 10, 14, 14),
            BackColor = AppTheme.Background
        };

        UiHelper.ConfigureGrid(_grid);
        UiHelper.AttachStatusFormatting(_grid, nameof(AppointmentListItem.Status));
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
        await LoadDropdownsAsync();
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

    private async Task LoadDropdownsAsync()
    {
        try
        {
            _patients = await _service.GetPatientsAsync();
            _doctors = await _service.GetDoctorsAsync();

            _isBinding = true;
            try
            {
                var docFilters = new List<SelectionOption> { new(0, "All Doctors") };
                docFilters.AddRange(_doctors);
                _cboFilterDoctor.DisplayMember = nameof(SelectionOption.Name);
                _cboFilterDoctor.ValueMember = nameof(SelectionOption.Id);
                _cboFilterDoctor.DataSource = docFilters;
                _cboFilterDoctor.SelectedIndex = 0;
            }
            finally
            {
                _isBinding = false;
            }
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
        }, _btnRefresh, _btnAdd, _btnEdit, _btnSearch, _btnComplete, _btnMarkCancelled);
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
                    MessageBox.Show(FindForm(), "No appointments match your search.", "Search",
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
        using var modal = new AppointmentModalForm(_service, _patients, _doctors, prefillPatientId: prefillPatientId);
        if (modal.ShowDialog(FindForm()) == DialogResult.OK)
        {
            await RefreshGridAsync();
        }
    }

    private async Task OpenEditModalAsync()
    {
        if (_grid.CurrentRow?.DataBoundItem is not AppointmentListItem appointment)
        {
            MessageBox.Show(FindForm(), "Select an appointment first.", "Edit",
                MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return;
        }

        using var modal = new AppointmentModalForm(_service, _patients, _doctors, existing: appointment);
        if (modal.ShowDialog(FindForm()) == DialogResult.OK)
        {
            await RefreshGridAsync();
        }
    }

    private async Task ChangeStatusAsync(string newStatus)
    {
        if (_grid.CurrentRow?.DataBoundItem is not AppointmentListItem appointment)
        {
            MessageBox.Show(FindForm(), "Select an appointment first.", "Status",
                MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return;
        }

        var verb = newStatus == Appointment.StatusCompleted ? "Completed" : "Cancelled";
        var confirm = MessageBox.Show(FindForm(),
            $"Mark appointment #{appointment.AppointmentId} ({appointment.PatientName} with {appointment.DoctorName} at {appointment.AppointmentDateTime:yyyy-MM-dd HH:mm}) as {verb}?\n\nThis cannot be undone.",
            $"Confirm {verb}", MessageBoxButtons.YesNo, MessageBoxIcon.Question);
        if (confirm != DialogResult.Yes) return;

        await RunBusyAsync(async () =>
        {
            try
            {
                var result = await _service.ChangeStatusAsync(appointment.AppointmentId, newStatus);
                if (!result.Success)
                {
                    MessageBox.Show(FindForm(), result.ErrorMessage, "Cannot Change Status",
                        MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return;
                }

                if (newStatus == Appointment.StatusCompleted)
                {
                    var createBill = MessageBox.Show(FindForm(),
                        "Appointment marked as Completed.\n\nWould you like to create a bill for this consultation now?",
                        "Create Bill?", MessageBoxButtons.YesNo, MessageBoxIcon.Question);
                    if (createBill == DialogResult.Yes)
                    {
                        NavigateTo(
                            AppSection.Billing,
                            appointment.PatientId,
                            $"Consultation with {appointment.DoctorName} ({appointment.AppointmentDateTime:yyyy-MM-dd})",
                            openCreateModal: true);
                        return;
                    }
                }

                await RefreshGridAsync();
            }
            catch (Exception ex)
            {
                ShowUnexpected(ex);
            }
        }, _btnComplete, _btnMarkCancelled, _btnEdit, _btnAdd);
    }

    private void ApplyFilters()
    {
        IEnumerable<AppointmentListItem> query = _allRows;

        var doctorId = _cboFilterDoctor.SelectedValue is int dId ? dId : 0;
        if (doctorId > 0)
        {
            query = query.Where(a => a.DoctorId == doctorId);
        }

        if (_cboFilterStatus.SelectedIndex > 0 && _cboFilterStatus.SelectedItem is string status)
        {
            query = query.Where(a => a.Status == status);
        }

        if (_cboFilterDate.SelectedIndex == 1)
        {
            query = query.Where(a => a.AppointmentDateTime.Date == DateTime.Today);
        }
        else if (_cboFilterDate.SelectedIndex == 2)
        {
            query = query.Where(a => a.AppointmentDateTime >= DateTime.Now && a.Status == Appointment.StatusScheduled);
        }

        BindRows(query.ToList());
    }

    private void BindRows(IReadOnlyList<AppointmentListItem> rows)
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

        _lblCount.Text = $"{rows.Count} appointment(s)";
        UpdateToolbarState();
    }

    private void UpdateToolbarState()
    {
        var selected = _grid.CurrentRow?.DataBoundItem as AppointmentListItem;
        var canModify = selected is not null && selected.Status == Appointment.StatusScheduled;
        _btnEdit.Text = selected is not null && !canModify ? "View" : "Edit";
        _btnComplete.Enabled = canModify;
        _btnMarkCancelled.Enabled = canModify;
    }

    private void ApplyHeaders()
    {
        UiHelper.SetColumn(_grid, nameof(AppointmentListItem.AppointmentId), "ID", fillWeight: 42, minWidth: 45);
        UiHelper.SetColumn(_grid, nameof(AppointmentListItem.AppointmentDateTime), "Date / Time", "yyyy-MM-dd HH:mm", 115, 115);
        UiHelper.SetColumn(_grid, nameof(AppointmentListItem.PatientName), "Patient", fillWeight: 120);
        UiHelper.SetColumn(_grid, nameof(AppointmentListItem.DoctorName), "Doctor", fillWeight: 120);
        UiHelper.SetColumn(_grid, nameof(AppointmentListItem.Status), "Status", fillWeight: 82, minWidth: 80);
        UiHelper.SetColumn(_grid, nameof(AppointmentListItem.Notes), "Notes", fillWeight: 145);
        UiHelper.HideColumns(_grid, nameof(AppointmentListItem.PatientId), nameof(AppointmentListItem.DoctorId));
    }
}
