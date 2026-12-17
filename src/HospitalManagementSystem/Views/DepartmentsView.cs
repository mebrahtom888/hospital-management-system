using HospitalManagementSystem.Forms.Modals;
using HospitalManagementSystem.Services;
using HospitalManagementSystem.Ui;
using HospitalManagementSystem.Utilities;

namespace HospitalManagementSystem.Views;

public class DepartmentsView : BaseModuleView
{
    private readonly IDepartmentService _service;

    private readonly TextBox _txtSearch = new();
    private readonly Label _lblCount = new();
    private readonly DataGridView _grid = new();

    private Button _btnAdd = null!;
    private Button _btnEdit = null!;
    private Button _btnDelete = null!;
    private Button _btnRefresh = null!;
    private Button _btnSearch = null!;

    private IReadOnlyList<DepartmentListItem> _rows = Array.Empty<DepartmentListItem>();

    public override string Title => "Departments";

    public DepartmentsView(IDepartmentService service)
    {
        _service = service;
        BuildUi();
    }

    private void BuildUi()
    {
        var searchStrip = UiHelper.CreateSearchStrip(
            _txtSearch,
            "Search departments by name or location...",
            320,
            _lblCount,
            SearchAsync,
            async () =>
            {
                _txtSearch.Clear();
                await RefreshGridAsync();
            },
            out _btnSearch);

        _btnAdd = UiHelper.CreatePrimaryButton("+ Add Department", 142, 32);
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
        UiHelper.AttachColumnSorting(_grid, () => _rows, BindRows);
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
        => await RefreshGridAsync();

    public override void HandleShortcut(Keys keyData)
    {
        if (keyData == (Keys.Control | Keys.F)) { _txtSearch.Focus(); _txtSearch.SelectAll(); }
        else if (keyData == Keys.F5) _ = RefreshGridAsync();
        else if (Permissions.CanManageMasterData && keyData == (Keys.Control | Keys.N)) _ = OpenAddModalAsync();
    }

    private async Task RefreshGridAsync()
    {
        await RunBusyAsync(async () =>
        {
            try
            {
                BindRows(await _service.GetAllAsync());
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
                var rows = await _service.SearchAsync(_txtSearch.Text);
                BindRows(rows);
                if (rows.Count == 0 && !string.IsNullOrWhiteSpace(_txtSearch.Text))
                {
                    MessageBox.Show(FindForm(), "No departments match your search.", "Search",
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
        using var modal = new DepartmentModalForm(_service);
        if (modal.ShowDialog(FindForm()) == DialogResult.OK)
        {
            await RefreshGridAsync();
        }
    }

    private async Task OpenEditModalAsync()
    {
        if (!Permissions.CanManageMasterData) return;
        if (_grid.CurrentRow?.DataBoundItem is not DepartmentListItem department)
        {
            MessageBox.Show(FindForm(), "Select a department first.", "Edit",
                MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return;
        }

        using var modal = new DepartmentModalForm(_service, department);
        if (modal.ShowDialog(FindForm()) == DialogResult.OK)
        {
            await RefreshGridAsync();
        }
    }

    private async Task DeleteSelectedAsync()
    {
        if (_grid.CurrentRow?.DataBoundItem is not DepartmentListItem department)
        {
            MessageBox.Show(FindForm(), "Select a department first.", "Delete",
                MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return;
        }

        if (department.DoctorCount > 0)
        {
            MessageBox.Show(FindForm(),
                $"'{department.Name}' has {department.DoctorCount} doctor(s) assigned and cannot be deleted.",
                "Cannot Delete", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return;
        }

        var confirm = MessageBox.Show(FindForm(),
            $"Delete department '{department.Name}' (ID {department.DepartmentId})?\n\nThis cannot be undone.",
            "Confirm Delete", MessageBoxButtons.YesNo, MessageBoxIcon.Warning);
        if (confirm != DialogResult.Yes) return;

        await RunBusyAsync(async () =>
        {
            try
            {
                var result = await _service.DeleteAsync(department.DepartmentId);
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

    private void BindRows(IReadOnlyList<DepartmentListItem> rows)
    {
        _rows = rows;
        _grid.DataSource = rows.ToList();
        ApplyHeaders();
        _grid.ClearSelection();
        _grid.CurrentCell = null;
        _lblCount.Text = $"{rows.Count} department(s)";
    }

    private void ApplyHeaders()
    {
        UiHelper.SetColumn(_grid, nameof(DepartmentListItem.DepartmentId), "ID", fillWeight: 42, minWidth: 45);
        UiHelper.SetColumn(_grid, nameof(DepartmentListItem.Name), "Department", fillWeight: 135);
        UiHelper.SetColumn(_grid, nameof(DepartmentListItem.Location), "Location", fillWeight: 120);
        UiHelper.SetColumn(_grid, nameof(DepartmentListItem.DoctorCount), "Doctors", "N0", 65, 65, DataGridViewContentAlignment.MiddleCenter);
        UiHelper.SetColumn(_grid, nameof(DepartmentListItem.Description), "Description", fillWeight: 175);
    }
}
