using HospitalManagementSystem.Forms.Modals;
using HospitalManagementSystem.Models;
using HospitalManagementSystem.Services;
using HospitalManagementSystem.Ui;
using HospitalManagementSystem.Utilities;

namespace HospitalManagementSystem.Views;

public class DoctorsView : BaseModuleView
{
    private readonly IDoctorService _service;

    private readonly TextBox _txtSearch = new();
    private readonly ComboBox _cboFilterDepartment = new() { Size = new Size(190, 29) };
    private readonly Label _lblCount = new();
    private readonly DataGridView _grid = new();

    private Button _btnAdd = null!;
    private Button _btnEdit = null!;
    private Button _btnDelete = null!;
    private Button _btnRefresh = null!;
    private Button _btnSearch = null!;

    private bool _isBinding;
    private IReadOnlyList<Department> _departments = Array.Empty<Department>();
    private IReadOnlyList<DoctorListItem> _allRows = Array.Empty<DoctorListItem>();
    private IReadOnlyList<DoctorListItem> _visibleRows = Array.Empty<DoctorListItem>();

    public override string Title => "Doctors";

    public DoctorsView(IDoctorService service)
    {
        _service = service;
        BuildUi();
    }

    private void BuildUi()
    {
        _cboFilterDepartment.SelectedIndexChanged += (_, _) =>
        {
            if (!_isBinding) ApplyFilters();
        };

        var searchStrip = UiHelper.CreateSearchStrip(
            _txtSearch,
            "Search doctors by name, specialization, phone or email...",
            320,
            _lblCount,
            SearchAsync,
            async () =>
            {
                _txtSearch.Clear();
                if (_cboFilterDepartment.Items.Count > 0) _cboFilterDepartment.SelectedIndex = 0;
                await RefreshGridAsync();
            },
            out _btnSearch,
            _cboFilterDepartment);

        _btnAdd = UiHelper.CreatePrimaryButton("+ Add Doctor", 122, 32);
        _btnAdd.Click += async (_, _) => await OpenAddModalAsync();

        _btnEdit = UiHelper.CreateSecondaryButton("Edit", 80, 32);
        _btnEdit.Click += async (_, _) => await OpenEditModalAsync();

        _btnDelete = UiHelper.CreateDangerButton("Delete", 84, 32);
        _btnDelete.Click += async (_, _) => await DeleteSelectedAsync();

        _btnRefresh = UiHelper.CreateSecondaryButton("Refresh", 88, 32);
        _btnRefresh.Click += async (_, _) => await RefreshGridAsync();

        var actions = Permissions.CanManageMasterData
            ? new Control[] { _btnAdd, _btnEdit, _btnDelete }
            : Array.Empty<Control>();
        var toolbar = UiHelper.CreateActionToolbar(_btnRefresh, actions);

        var gridHost = new Panel
        {
            Dock = DockStyle.Fill,
            Padding = new Padding(14, 10, 14, 14),
            BackColor = AppTheme.Background
        };

        UiHelper.ConfigureGrid(_grid);
        UiHelper.AttachColumnSorting(_grid, () => _visibleRows, rows => BindRows(rows));
        if (Permissions.CanManageMasterData)
        {
            UiHelper.AttachRowDoubleClick(_grid, () => _ = OpenEditModalAsync());
        }

        gridHost.Controls.Add(_grid);

        Controls.Add(gridHost);
        Controls.Add(toolbar);
        Controls.Add(searchStrip);
    }

    public override async Task OnActivatedAsync(NavigationRequest? request = null)
    {
        await LoadDepartmentsAsync();
        await RefreshGridAsync();
    }

    public override void HandleShortcut(Keys keyData)
    {
        if (keyData == (Keys.Control | Keys.F)) { _txtSearch.Focus(); _txtSearch.SelectAll(); }
        else if (keyData == Keys.F5) _ = RefreshGridAsync();
        else if (Permissions.CanManageMasterData && keyData == (Keys.Control | Keys.N)) _ = OpenAddModalAsync();
    }

    private async Task LoadDepartmentsAsync()
    {
        try
        {
            _departments = await _service.GetDepartmentsAsync();
            _isBinding = true;
            try
            {
                var filterItems = new List<SelectionOption> { new(0, "All Departments") };
                filterItems.AddRange(_departments.Select(d => new SelectionOption(d.DepartmentId, d.Name)));
                _cboFilterDepartment.DisplayMember = nameof(SelectionOption.Name);
                _cboFilterDepartment.ValueMember = nameof(SelectionOption.Id);
                _cboFilterDepartment.DataSource = filterItems;
                _cboFilterDepartment.SelectedIndex = 0;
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
        }, _btnRefresh, _btnAdd, _btnEdit, _btnDelete, _btnSearch);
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
                    MessageBox.Show(FindForm(), "No doctors match your search.", "Search",
                        MessageBoxButtons.OK, MessageBoxIcon.Information);
                }
            }
            catch (Exception ex)
            {
                ShowUnexpected(ex);
            }
        }, _btnSearch, _btnRefresh);
    }

    private async Task OpenAddModalAsync()
    {
        if (!Permissions.CanManageMasterData) return;
        using var modal = new DoctorModalForm(_service, _departments);
        if (modal.ShowDialog(FindForm()) == DialogResult.OK)
        {
            await RefreshGridAsync();
        }
    }

    private async Task OpenEditModalAsync()
    {
        if (!Permissions.CanManageMasterData) return;
        if (_grid.CurrentRow?.DataBoundItem is not DoctorListItem doctor)
        {
            MessageBox.Show(FindForm(), "Select a doctor first.", "Edit",
                MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return;
        }

        using var modal = new DoctorModalForm(_service, _departments, doctor);
        if (modal.ShowDialog(FindForm()) == DialogResult.OK)
        {
            await RefreshGridAsync();
        }
    }

    private async Task DeleteSelectedAsync()
    {
        if (_grid.CurrentRow?.DataBoundItem is not DoctorListItem doctor)
        {
            MessageBox.Show(FindForm(), "Select a doctor first.", "Delete",
                MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return;
        }

        var confirm = MessageBox.Show(FindForm(),
            $"Delete doctor '{doctor.FullName}' (ID {doctor.DoctorId})?\n\nThis cannot be undone.",
            "Confirm Delete", MessageBoxButtons.YesNo, MessageBoxIcon.Warning);
        if (confirm != DialogResult.Yes) return;

        await RunBusyAsync(async () =>
        {
            try
            {
                var result = await _service.DeleteAsync(doctor.DoctorId);
                if (!result.Success)
                {
                    MessageBox.Show(FindForm(), result.ErrorMessage, "Cannot Delete",
                        MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return;
                }

                await RefreshGridAsync();
            }
            catch (Exception ex)
            {
                ShowUnexpected(ex);
            }
        }, _btnDelete, _btnEdit, _btnAdd);
    }

    private void ApplyFilters()
    {
        var deptId = _cboFilterDepartment.SelectedValue is int id ? id : 0;
        var filtered = deptId > 0
            ? _allRows.Where(d => d.DepartmentId == deptId).ToList()
            : _allRows.ToList();

        BindRows(filtered);
    }

    private void BindRows(IReadOnlyList<DoctorListItem> rows)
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

        _lblCount.Text = $"{rows.Count} doctor(s)";
    }

    private void ApplyHeaders()
    {
        UiHelper.SetColumn(_grid, nameof(DoctorListItem.DoctorId), "ID", fillWeight: 42, minWidth: 45);
        UiHelper.SetColumn(_grid, nameof(DoctorListItem.FullName), "Full Name", fillWeight: 130);
        UiHelper.SetColumn(_grid, nameof(DoctorListItem.Specialization), "Specialization", fillWeight: 120);
        UiHelper.SetColumn(_grid, nameof(DoctorListItem.DepartmentName), "Department", fillWeight: 110);
        UiHelper.SetColumn(_grid, nameof(DoctorListItem.PhoneNumber), "Phone", fillWeight: 95);
        UiHelper.SetColumn(_grid, nameof(DoctorListItem.Email), "E-mail", fillWeight: 145);
        UiHelper.HideColumns(_grid, nameof(DoctorListItem.DepartmentId));
    }
}
