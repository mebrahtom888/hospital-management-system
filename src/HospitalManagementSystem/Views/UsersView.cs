using HospitalManagementSystem.Forms.Modals;
using HospitalManagementSystem.Services;
using HospitalManagementSystem.Ui;
using HospitalManagementSystem.Utilities;

namespace HospitalManagementSystem.Views;

public class UsersView : BaseModuleView
{
    private readonly IUserService _service;

    private readonly TextBox _txtSearch = new();
    private readonly Label _lblCount = new();
    private readonly DataGridView _grid = new();

    private Button _btnAdd = null!;
    private Button _btnEdit = null!;
    private Button _btnResetPassword = null!;
    private Button _btnRefresh = null!;
    private Button _btnSearch = null!;

    private IReadOnlyList<UserListItem> _rows = Array.Empty<UserListItem>();
    private IReadOnlyList<UserGridRow> _gridRows = Array.Empty<UserGridRow>();

    public override string Title => "User Accounts";

    public UsersView(IUserService service)
    {
        _service = service;
        BuildUi();
    }

    private void BuildUi()
    {
        var searchStrip = UiHelper.CreateSearchStrip(
            _txtSearch,
            "Search users by username, full name or role...",
            320,
            _lblCount,
            SearchAsync,
            async () =>
            {
                _txtSearch.Clear();
                await RefreshGridAsync();
            },
            out _btnSearch);

        _btnAdd = UiHelper.CreatePrimaryButton("+ Add User", 112, 32);
        _btnAdd.Click += async (_, _) => await OpenAddModalAsync();

        _btnEdit = UiHelper.CreateSecondaryButton("Edit", 80, 32);
        _btnEdit.Click += async (_, _) => await OpenEditModalAsync();

        _btnResetPassword = UiHelper.CreateDangerButton("Reset Password", 130, 32);
        _btnResetPassword.Click += async (_, _) => await OpenResetPasswordModalAsync();

        _btnRefresh = UiHelper.CreateSecondaryButton("Refresh", 88, 32);
        _btnRefresh.Click += async (_, _) => await RefreshGridAsync();

        var toolbar = UiHelper.CreateActionToolbar(_btnRefresh, _btnAdd, _btnEdit, _btnResetPassword);

        var gridHost = new Panel
        {
            Dock = DockStyle.Fill,
            Padding = new Padding(14, 10, 14, 14),
            BackColor = AppTheme.Background
        };

        UiHelper.ConfigureGrid(_grid);
        UiHelper.AttachStatusFormatting(_grid, nameof(UserGridRow.Status));
        UiHelper.AttachColumnSorting(_grid, () => _gridRows, BindGridRows);
        UiHelper.AttachRowDoubleClick(_grid, () => _ = OpenEditModalAsync());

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
        else if (keyData == (Keys.Control | Keys.N)) _ = OpenAddModalAsync();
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
        }, _btnRefresh, _btnAdd, _btnEdit, _btnResetPassword, _btnSearch);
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
                    MessageBox.Show(FindForm(), "No accounts match your search.", "Search",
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
        using var modal = new UserModalForm(_service);
        if (modal.ShowDialog(FindForm()) == DialogResult.OK)
        {
            await RefreshGridAsync();
        }
    }

    private async Task OpenEditModalAsync()
    {
        if (_grid.CurrentRow?.DataBoundItem is not UserGridRow row)
        {
            MessageBox.Show(FindForm(), "Select an account first.", "Edit",
                MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return;
        }

        var user = _rows.FirstOrDefault(u => u.UserId == row.UserId);
        if (user is null) return;

        using var modal = new UserModalForm(_service, user);
        if (modal.ShowDialog(FindForm()) == DialogResult.OK)
        {
            await RefreshGridAsync();
        }
    }

    private async Task OpenResetPasswordModalAsync()
    {
        if (_grid.CurrentRow?.DataBoundItem is not UserGridRow row)
        {
            MessageBox.Show(FindForm(), "Select an account first.", "Reset Password",
                MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return;
        }

        var user = _rows.FirstOrDefault(u => u.UserId == row.UserId);
        if (user is null) return;

        using var modal = new ResetPasswordModalForm(_service, user);
        if (modal.ShowDialog(FindForm()) == DialogResult.OK)
        {
            MessageBox.Show(FindForm(), $"Password reset for '{user.Username}'.", "Password Reset",
                MessageBoxButtons.OK, MessageBoxIcon.Information);
        }
    }

    private void BindRows(IReadOnlyList<UserListItem> rows)
    {
        _rows = rows;
        BindGridRows(rows.Select(UserGridRow.FromDto).ToList());
    }

    private void BindGridRows(IReadOnlyList<UserGridRow> gridRows)
    {
        _gridRows = gridRows;
        _grid.DataSource = gridRows.ToList();
        ApplyHeaders();
        _grid.ClearSelection();
        _grid.CurrentCell = null;
        _lblCount.Text = $"{gridRows.Count} account(s)";
    }

    private void ApplyHeaders()
    {
        UiHelper.SetColumn(_grid, nameof(UserGridRow.UserId), "ID", fillWeight: 42, minWidth: 45);
        UiHelper.SetColumn(_grid, nameof(UserGridRow.Username), "Username", fillWeight: 110);
        UiHelper.SetColumn(_grid, nameof(UserGridRow.FullName), "Full Name", fillWeight: 145);
        UiHelper.SetColumn(_grid, nameof(UserGridRow.Role), "Role", fillWeight: 80);
        UiHelper.SetColumn(_grid, nameof(UserGridRow.Status), "Status", fillWeight: 85, minWidth: 80);
        UiHelper.SetColumn(_grid, nameof(UserGridRow.CreatedAt), "Created", "yyyy-MM-dd HH:mm", 115);
    }

    private sealed record UserGridRow(
        int UserId,
        string Username,
        string FullName,
        string Role,
        string Status,
        DateTime CreatedAt)
    {
        public static UserGridRow FromDto(UserListItem u) => new(
            u.UserId,
            u.Username,
            u.FullName,
            u.Role,
            u.IsActive ? "Active" : "Disabled",
            u.CreatedAt.Kind == DateTimeKind.Utc ? u.CreatedAt.ToLocalTime() : u.CreatedAt);
    }
}
