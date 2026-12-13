using HospitalManagementSystem.Models;
using HospitalManagementSystem.Services;
using HospitalManagementSystem.Utilities;

namespace HospitalManagementSystem.Forms;

/// <summary>
/// Admin-only account administration: create accounts, edit profile/role,
/// enable/disable and reset passwords. Accounts are never deleted - they are
/// disabled so history stays intact. Enforced by <see cref="IUserService"/>;
/// this form only collects input.
/// </summary>
public class UserForm : Form
{
    private readonly IUserService _service;

    // editor (left panel)
    private readonly TextBox _txtId = new();
    private readonly TextBox _txtUsername = new();
    private readonly TextBox _txtFullName = new();
    private readonly ComboBox _cboRole = new();
    private readonly CheckBox _chkActive = new();
    private readonly TextBox _txtPassword = new();
    private readonly TextBox _txtConfirm = new();
    private readonly Label _lblCreated = new();
    private readonly Label _lblError = new();

    // search / grid
    private readonly TextBox _txtSearch = new();
    private readonly Label _lblCount = new();
    private readonly DataGridView _grid = new();

    private int? _currentId;

    public UserForm(IUserService service)
    {
        _service = service;
        BuildUi();
    }

    private void BuildUi()
    {
        Text = "Hospital Management System - User Management";
        Size = new Size(1180, 740);
        MinimumSize = new Size(980, 640);
        StartPosition = FormStartPosition.CenterParent;
        BackColor = AppTheme.Background;
        Font = new Font("Segoe UI", 9.5F);

        // ---------------------------------------------------------------- header
        var header = new Panel { Dock = DockStyle.Top, Height = 60, BackColor = AppTheme.Surface };

        var lblTitle = new Label
        {
            Text = "User Management",
            Font = new Font("Segoe UI", 16F, FontStyle.Bold),
            ForeColor = AppTheme.TextDark,
            AutoSize = true,
            Location = new Point(20, 16)
        };

        var lblRule = new Label
        {
            Text = "Accounts are disabled, never deleted",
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
        _txtSearch.PlaceholderText = "Username, full name or role";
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
        _lblCount.Location = new Point(820, 19);

        searchStrip.Controls.Add(lblSearch);
        searchStrip.Controls.Add(_txtSearch);
        searchStrip.Controls.Add(btnSearch);
        searchStrip.Controls.Add(btnClearSearch);
        searchStrip.Controls.Add(lblHint);
        searchStrip.Controls.Add(_lblCount);
        searchStrip.Resize += (_, _) => _lblCount.Left = searchStrip.ClientSize.Width - _lblCount.Width - 20;

        // -------------------------------------------------------------- toolbar
        var toolbar = new Panel { Dock = DockStyle.Top, Height = 50, BackColor = AppTheme.Surface };

        var btnAdd = CreateButton("Add User", 16, 8, 104, 34, AppTheme.Surface, AppTheme.TextDark);
        btnAdd.FlatAppearance.BorderColor = AppTheme.Border;
        btnAdd.Click += (_, _) => ClearForm();

        var btnEdit = CreateButton("Edit", 130, 8, 96, 34, AppTheme.Surface, AppTheme.TextDark);
        btnEdit.FlatAppearance.BorderColor = AppTheme.Border;
        btnEdit.Click += (_, _) => EditSelected();

        var btnSave = CreateButton("Save", 236, 8, 104, 34, AppTheme.Primary, Color.White);
        btnSave.Font = new Font("Segoe UI", 9.5F, FontStyle.Bold);
        btnSave.Click += async (_, _) => await SaveAsync();

        var btnReset = CreateButton("Reset Password", 350, 8, 138, 34, AppTheme.Surface, AppTheme.Danger);
        btnReset.FlatAppearance.BorderColor = AppTheme.Border;
        btnReset.Click += async (_, _) => await ResetPasswordAsync();

        var btnCancel = CreateButton("Cancel", 498, 8, 104, 34, AppTheme.Surface, AppTheme.TextDark);
        btnCancel.FlatAppearance.BorderColor = AppTheme.Border;
        btnCancel.Click += (_, _) => ClearForm();

        var btnRefresh = CreateButton("Refresh", 0, 8, 104, 34, AppTheme.Surface, AppTheme.TextDark);
        btnRefresh.FlatAppearance.BorderColor = AppTheme.Border;
        btnRefresh.Anchor = AnchorStyles.Top | AnchorStyles.Right;
        btnRefresh.Click += async (_, _) => await RefreshGridAsync();

        toolbar.Controls.Add(btnAdd);
        toolbar.Controls.Add(btnEdit);
        toolbar.Controls.Add(btnSave);
        toolbar.Controls.Add(btnReset);
        toolbar.Controls.Add(btnCancel);
        toolbar.Controls.Add(btnRefresh);
        toolbar.Resize += (_, _) => btnRefresh.Left = toolbar.ClientSize.Width - btnRefresh.Width - 16;

        // ------------------------------------------------------ editor (left)
        var inputPanel = new Panel { Dock = DockStyle.Left, Width = 340, BackColor = AppTheme.Surface };

        inputPanel.Controls.Add(CreateFieldLabel("User ID", 10));
        _txtId.Location = new Point(16, 30);
        _txtId.Size = new Size(308, 27);
        _txtId.ReadOnly = true;
        _txtId.BackColor = AppTheme.SurfaceAlt;
        _txtId.Text = "NEW";
        inputPanel.Controls.Add(_txtId);

        inputPanel.Controls.Add(CreateFieldLabel("Username * (fixed after creation)", 66));
        _txtUsername.Location = new Point(16, 86);
        _txtUsername.Size = new Size(308, 27);
        _txtUsername.MaxLength = 50;
        inputPanel.Controls.Add(_txtUsername);

        inputPanel.Controls.Add(CreateFieldLabel("Full Name *", 122));
        _txtFullName.Location = new Point(16, 142);
        _txtFullName.Size = new Size(308, 27);
        _txtFullName.MaxLength = 100;
        inputPanel.Controls.Add(_txtFullName);

        inputPanel.Controls.Add(CreateFieldLabel("Role *", 158));
        _cboRole.Location = new Point(16, 178);
        _cboRole.Size = new Size(308, 30);
        _cboRole.DropDownStyle = ComboBoxStyle.DropDownList;
        _cboRole.Items.AddRange(new object[] { User.RoleAdmin, User.RoleStaff });
        _cboRole.SelectedIndex = 1;
        inputPanel.Controls.Add(_cboRole);

        _chkActive.Location = new Point(16, 216);
        _chkActive.Size = new Size(308, 24);
        _chkActive.Text = "Account active (can log in)";
        _chkActive.Checked = true;
        inputPanel.Controls.Add(_chkActive);

        inputPanel.Controls.Add(CreateFieldLabel("Password * (new accounts only)", 250));
        _txtPassword.Location = new Point(16, 270);
        _txtPassword.Size = new Size(308, 27);
        _txtPassword.UseSystemPasswordChar = true;
        _txtPassword.MaxLength = 100;
        inputPanel.Controls.Add(_txtPassword);

        inputPanel.Controls.Add(CreateFieldLabel("Confirm Password *", 306));
        _txtConfirm.Location = new Point(16, 326);
        _txtConfirm.Size = new Size(308, 27);
        _txtConfirm.UseSystemPasswordChar = true;
        _txtConfirm.MaxLength = 100;
        inputPanel.Controls.Add(_txtConfirm);

        _lblCreated.Location = new Point(16, 364);
        _lblCreated.AutoSize = true;
        _lblCreated.ForeColor = AppTheme.TextMuted;
        inputPanel.Controls.Add(_lblCreated);

        var lblNote = new Label
        {
            Text = "Policy: password 8+ characters with a letter and a digit.\n" +
                   "Use Reset Password to change someone else's password.",
            AutoSize = false,
            Size = new Size(308, 34),
            Location = new Point(16, 390),
            ForeColor = AppTheme.TextMuted,
            Font = new Font("Segoe UI", 8.5F)
        };
        inputPanel.Controls.Add(lblNote);

        _lblError.Location = new Point(16, 430);
        _lblError.Size = new Size(308, 90);
        _lblError.ForeColor = AppTheme.Danger;
        _lblError.Font = new Font("Segoe UI", 9F);
        inputPanel.Controls.Add(_lblError);

        // ------------------------------------------------------ grid (fill)
        var gridPanel = new Panel { Dock = DockStyle.Fill, Padding = new Padding(12, 0, 14, 6) };
        ConfigureGrid(_grid);
        gridPanel.Controls.Add(_grid);

        // Dock order: last control added is laid out first.
        Controls.Add(gridPanel);
        Controls.Add(inputPanel);
        Controls.Add(toolbar);
        Controls.Add(searchStrip);
        Controls.Add(header);

        _grid.SelectionChanged += (_, _) => LoadSelectedIntoForm();

        ClearForm();
    }

    protected override async void OnShown(EventArgs e)
    {
        base.OnShown(e);
        await RefreshGridAsync();
    }

    // ------------------------------------------------------------- operations

    private async Task RefreshGridAsync()
    {
        try
        {
            Bind(await _service.GetAllAsync());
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
            Bind(rows);

            if (rows.Count == 0 && !string.IsNullOrWhiteSpace(_txtSearch.Text))
            {
                MessageBox.Show(this, "No accounts match your search.", "Search",
                    MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
        }
        catch (Exception ex)
        {
            ShowUnexpected(ex);
        }
    }

    private void Bind(IReadOnlyList<UserListItem> rows)
    {
        _grid.DataSource = rows.ToList();
        ApplyHeaders();
        _lblCount.Text = $"{rows.Count} account(s)";
        _lblCount.Left = Math.Max(0, _lblCount.Parent!.ClientSize.Width - _lblCount.Width - 20);
    }

    private async Task SaveAsync()
    {
        ShowError(string.Empty);

        if (_currentId is null)
        {
            var user = new User
            {
                Username = _txtUsername.Text,
                FullName = _txtFullName.Text,
                Role = _cboRole.SelectedItem as string ?? User.RoleStaff,
                IsActive = _chkActive.Checked
            };

            try
            {
                var result = await _service.CreateAsync(user, _txtPassword.Text, _txtConfirm.Text);
                if (!result.Success)
                {
                    ShowError(result.ErrorMessage);
                    return;
                }

                MessageBox.Show(this, $"Account '{user.Username}' created.", "Saved",
                    MessageBoxButtons.OK, MessageBoxIcon.Information);

                ClearForm();
                await RefreshGridAsync();
            }
            catch (Exception ex)
            {
                ShowUnexpected(ex);
            }
        }
        else
        {
            var user = new User
            {
                UserId = _currentId.Value,
                Username = _txtUsername.Text,
                FullName = _txtFullName.Text,
                Role = _cboRole.SelectedItem as string ?? User.RoleStaff,
                IsActive = _chkActive.Checked
            };

            try
            {
                var result = await _service.UpdateAsync(user);
                if (!result.Success)
                {
                    ShowError(result.ErrorMessage);
                    return;
                }

                MessageBox.Show(this, "Account updated.", "Saved",
                    MessageBoxButtons.OK, MessageBoxIcon.Information);

                ClearForm();
                await RefreshGridAsync();
            }
            catch (Exception ex)
            {
                ShowUnexpected(ex);
            }
        }
    }

    private async Task ResetPasswordAsync()
    {
        if (_currentId is null)
        {
            MessageBox.Show(this,
                "Select the account to reset first, then type the new password " +
                "in the Password / Confirm fields.",
                "Reset Password", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return;
        }

        var confirm = MessageBox.Show(this,
            $"Set a new password for '{_txtUsername.Text}'?\n\n" +
            "The old password stops working immediately.",
            "Confirm Reset", MessageBoxButtons.YesNo, MessageBoxIcon.Question);

        if (confirm != DialogResult.Yes)
        {
            return;
        }

        try
        {
            var result = await _service.ResetPasswordAsync(
                _currentId.Value, _txtPassword.Text, _txtConfirm.Text);

            if (!result.Success)
            {
                ShowError(result.ErrorMessage);
                return;
            }

            _txtPassword.Clear();
            _txtConfirm.Clear();

            MessageBox.Show(this, "Password reset successfully.", "Reset Complete",
                MessageBoxButtons.OK, MessageBoxIcon.Information);
        }
        catch (Exception ex)
        {
            ShowUnexpected(ex);
        }
    }

    private void EditSelected()
    {
        if (_grid.CurrentRow?.DataBoundItem is null)
        {
            MessageBox.Show(this, "Select an account in the list first.", "Edit",
                MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return;
        }

        LoadSelectedIntoForm();
        _txtFullName.Focus();
    }

    // ------------------------------------------------------------ form state

    private void LoadSelectedIntoForm()
    {
        if (_grid.CurrentRow?.DataBoundItem is not UserListItem user)
        {
            return;
        }

        _currentId = user.UserId;
        _txtId.Text = user.UserId.ToString();
        _txtUsername.Text = user.Username;
        _txtUsername.ReadOnly = true;
        _txtUsername.BackColor = AppTheme.SurfaceAlt;
        _txtFullName.Text = user.FullName;
        _cboRole.SelectedItem = user.Role;
        _chkActive.Checked = user.IsActive;
        _txtPassword.Clear();
        _txtConfirm.Clear();
        _lblCreated.Text = $"Created: {user.CreatedAt.ToLocalTime():yyyy-MM-dd HH:mm}";
        ShowError(string.Empty);
    }

    private void ClearForm()
    {
        _currentId = null;
        _txtId.Text = "NEW";
        _txtUsername.Clear();
        _txtUsername.ReadOnly = false;
        _txtUsername.BackColor = Color.White;
        _txtFullName.Clear();
        _cboRole.SelectedIndex = 1;
        _chkActive.Checked = true;
        _txtPassword.Clear();
        _txtConfirm.Clear();
        _lblCreated.Text = string.Empty;
        ShowError(string.Empty);
        _txtUsername.Focus();
    }

    private void ShowError(string message) => _lblError.Text = message;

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

    private void ApplyHeaders()
    {
        SetHeader(nameof(UserListItem.Username), "Username");
        SetHeader(nameof(UserListItem.FullName), "Full Name");
        SetHeader(nameof(UserListItem.Role), "Role");
        SetHeader(nameof(UserListItem.IsActive), "Active");
        SetHeader(nameof(UserListItem.CreatedAt), "Created", "yyyy-MM-dd HH:mm");

        if (_grid.Columns.Contains(nameof(UserListItem.UserId)))
        {
            _grid.Columns[nameof(UserListItem.UserId)].Visible = false;
        }
    }

    private void SetHeader(string columnName, string header, string? format = null)
    {
        if (!_grid.Columns.Contains(columnName))
        {
            return;
        }

        var column = _grid.Columns[columnName];
        column.HeaderText = header;
        column.SortMode = DataGridViewColumnSortMode.NotSortable;

        if (format is not null)
        {
            column.DefaultCellStyle.Format = format;
        }
    }
}
