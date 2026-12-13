using HospitalManagementSystem.Models;
using HospitalManagementSystem.Services;
using HospitalManagementSystem.Utilities;

namespace HospitalManagementSystem.Forms;

/// <summary>
/// Doctor management screen: add, search, edit and delete doctors.
/// Department choices come from the database via <see cref="IDoctorService"/>.
/// </summary>
public class DoctorForm : Form
{
    private readonly IDoctorService _service;

    private readonly TextBox _txtId = new();
    private readonly TextBox _txtName = new();
    private readonly TextBox _txtSpecialization = new();
    private readonly TextBox _txtPhone = new();
    private readonly TextBox _txtEmail = new();
    private readonly ComboBox _cboDepartment = new();
    private readonly Label _lblError = new();

    private readonly TextBox _txtSearch = new();
    private readonly Label _lblCount = new();
    private readonly DataGridView _grid = new();

    private int? _currentId;

    public DoctorForm(IDoctorService service)
    {
        _service = service;
        BuildUi();
    }

    private void BuildUi()
    {
        Text = "Hospital Management System - Doctors";
        Size = new Size(1180, 760);
        MinimumSize = new Size(980, 680);
        StartPosition = FormStartPosition.CenterParent;
        BackColor = AppTheme.Background;
        Font = new Font("Segoe UI", 9.5F);

        // ---------------------------------------------------------------- header
        var header = new Panel { Dock = DockStyle.Top, Height = 60, BackColor = AppTheme.Surface };

        var lblTitle = new Label
        {
            Text = "Doctor Management",
            Font = new Font("Segoe UI", 16F, FontStyle.Bold),
            ForeColor = AppTheme.TextDark,
            AutoSize = true,
            Location = new Point(20, 16)
        };

        var lblUser = new Label
        {
            Text = SessionManager.DisplayName,
            Font = new Font("Segoe UI", 9F),
            ForeColor = AppTheme.TextMuted,
            AutoSize = true,
            Anchor = AnchorStyles.Top | AnchorStyles.Right,
            Location = new Point(900, 22)
        };

        header.Controls.Add(lblTitle);
        header.Controls.Add(lblUser);
        header.Resize += (_, _) => lblUser.Left = header.ClientSize.Width - lblUser.Width - 20;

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
        _txtSearch.Size = new Size(280, 27);
        _txtSearch.MaxLength = 100;
        _txtSearch.PlaceholderText = "Name, specialization, phone, e-mail or department";
        _txtSearch.KeyDown += async (_, e) =>
        {
            if (e.KeyCode == Keys.Enter)
            {
                e.SuppressKeyPress = true;
                await SearchAsync();
            }
        };

        var btnSearch = CreateButton("Search", 372, 11, 96, 32, AppTheme.Primary, Color.White);
        btnSearch.Click += async (_, _) => await SearchAsync();

        var btnClearSearch = CreateButton("Clear", 478, 11, 96, 32, AppTheme.Surface, AppTheme.TextDark);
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
            Location = new Point(590, 19),
            ForeColor = AppTheme.TextMuted,
            Font = new Font("Segoe UI", 8.5F)
        };

        _lblCount.AutoSize = true;
        _lblCount.ForeColor = AppTheme.TextMuted;
        _lblCount.Anchor = AnchorStyles.Top | AnchorStyles.Right;
        _lblCount.Location = new Point(860, 19);

        searchStrip.Controls.Add(lblSearch);
        searchStrip.Controls.Add(_txtSearch);
        searchStrip.Controls.Add(btnSearch);
        searchStrip.Controls.Add(btnClearSearch);
        searchStrip.Controls.Add(lblHint);
        searchStrip.Controls.Add(_lblCount);
        searchStrip.Resize += (_, _) => _lblCount.Left = searchStrip.ClientSize.Width - _lblCount.Width - 20;

        // -------------------------------------------------------------- toolbar
        var toolbar = new Panel { Dock = DockStyle.Top, Height = 50, BackColor = AppTheme.Surface };

        var btnAdd = CreateButton("Add New", 16, 8, 104, 34, AppTheme.Surface, AppTheme.TextDark);
        btnAdd.FlatAppearance.BorderColor = AppTheme.Border;
        btnAdd.Click += (_, _) => ClearForm();

        var btnEdit = CreateButton("Edit", 130, 8, 96, 34, AppTheme.Surface, AppTheme.TextDark);
        btnEdit.FlatAppearance.BorderColor = AppTheme.Border;
        btnEdit.Click += (_, _) => EditSelected();

        var btnDelete = CreateButton("Delete", 236, 8, 96, 34, AppTheme.Surface, AppTheme.Danger);
        btnDelete.FlatAppearance.BorderColor = AppTheme.Border;
        btnDelete.Click += async (_, _) => await DeleteSelectedAsync();

        var btnSave = CreateButton("Save", 348, 8, 104, 34, AppTheme.Primary, Color.White);
        btnSave.Font = new Font("Segoe UI", 9.5F, FontStyle.Bold);
        btnSave.Click += async (_, _) => await SaveAsync();

        var btnCancel = CreateButton("Cancel", 462, 8, 104, 34, AppTheme.Surface, AppTheme.TextDark);
        btnCancel.FlatAppearance.BorderColor = AppTheme.Border;
        btnCancel.Click += (_, _) => ClearForm();

        var btnRefresh = CreateButton("Refresh", 0, 8, 104, 34, AppTheme.Surface, AppTheme.TextDark);
        btnRefresh.FlatAppearance.BorderColor = AppTheme.Border;
        btnRefresh.Anchor = AnchorStyles.Top | AnchorStyles.Right;
        btnRefresh.Click += async (_, _) => await RefreshGridAsync();

        toolbar.Controls.Add(btnAdd);
        toolbar.Controls.Add(btnEdit);
        toolbar.Controls.Add(btnDelete);
        toolbar.Controls.Add(btnSave);
        toolbar.Controls.Add(btnCancel);
        toolbar.Controls.Add(btnRefresh);
        toolbar.Resize += (_, _) => btnRefresh.Left = toolbar.ClientSize.Width - btnRefresh.Width - 16;

        // ----------------------------------------------------------- input area
        var inputPanel = new Panel { Dock = DockStyle.Left, Width = 360, BackColor = AppTheme.Surface };

        inputPanel.Controls.Add(CreateFieldLabel("Doctor ID", 10));
        _txtId.Location = new Point(16, 30);
        _txtId.Size = new Size(328, 27);
        _txtId.ReadOnly = true;
        _txtId.BackColor = AppTheme.SurfaceAlt;
        _txtId.Text = "NEW";
        inputPanel.Controls.Add(_txtId);

        inputPanel.Controls.Add(CreateFieldLabel("Full Name *", 66));
        _txtName.Location = new Point(16, 86);
        _txtName.Size = new Size(328, 27);
        _txtName.MaxLength = 100;
        inputPanel.Controls.Add(_txtName);

        inputPanel.Controls.Add(CreateFieldLabel("Specialization *", 122));
        _txtSpecialization.Location = new Point(16, 142);
        _txtSpecialization.Size = new Size(328, 27);
        _txtSpecialization.MaxLength = 100;
        inputPanel.Controls.Add(_txtSpecialization);

        inputPanel.Controls.Add(CreateFieldLabel("Phone Number *", 178));
        _txtPhone.Location = new Point(16, 198);
        _txtPhone.Size = new Size(328, 27);
        _txtPhone.MaxLength = 20;
        inputPanel.Controls.Add(_txtPhone);

        inputPanel.Controls.Add(CreateFieldLabel("E-mail *", 234));
        _txtEmail.Location = new Point(16, 254);
        _txtEmail.Size = new Size(328, 27);
        _txtEmail.MaxLength = 100;
        inputPanel.Controls.Add(_txtEmail);

        inputPanel.Controls.Add(CreateFieldLabel("Department *", 290));
        _cboDepartment.Location = new Point(16, 310);
        _cboDepartment.Size = new Size(328, 30);
        _cboDepartment.DropDownStyle = ComboBoxStyle.DropDownList;
        _cboDepartment.DisplayMember = nameof(Department.Name);
        _cboDepartment.ValueMember = nameof(Department.DepartmentId);
        inputPanel.Controls.Add(_cboDepartment);

        _lblError.Location = new Point(16, 352);
        _lblError.Size = new Size(328, 80);
        _lblError.ForeColor = AppTheme.Danger;
        _lblError.Font = new Font("Segoe UI", 9F);
        inputPanel.Controls.Add(_lblError);

        // ----------------------------------------------------------------- grid
        var gridPanel = new Panel { Dock = DockStyle.Fill, Padding = new Padding(12, 0, 14, 14) };
        ConfigureGrid(_grid);
        gridPanel.Controls.Add(_grid);

        Controls.Add(gridPanel);
        Controls.Add(inputPanel);
        Controls.Add(toolbar);
        Controls.Add(searchStrip);
        Controls.Add(header);

        _grid.SelectionChanged += (_, _) => LoadSelectedIntoForm();

        // Staff gets a read-only viewer for master data: no action buttons,
        // greyed-out fields (the service would refuse anyway).
        if (!Permissions.IsAdmin)
        {
            btnAdd.Visible = false;
            btnEdit.Visible = false;
            btnDelete.Visible = false;
            btnSave.Visible = false;
            btnCancel.Visible = false;

            var lblViewOnly = new Label
            {
                Text = "View only - an administrator can add or edit doctors.",
                AutoSize = true,
                Location = new Point(16, 17),
                ForeColor = AppTheme.TextMuted,
                Font = new Font("Segoe UI", 9F, FontStyle.Italic)
            };
            toolbar.Controls.Add(lblViewOnly);

            inputPanel.Enabled = false;
        }

        ClearForm();
    }

    protected override async void OnShown(EventArgs e)
    {
        base.OnShown(e);
        await LoadDepartmentsAsync();
        await RefreshGridAsync();
    }

    // ------------------------------------------------------------- operations

    private async Task LoadDepartmentsAsync()
    {
        try
        {
            var departments = await _service.GetDepartmentsAsync();
            _cboDepartment.DataSource = departments.ToList();
            _cboDepartment.SelectedIndex = -1;
        }
        catch (Exception ex)
        {
            ShowUnexpected(ex);
        }
    }

    private async Task RefreshGridAsync()
    {
        try
        {
            BindRows(await _service.GetAllAsync());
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
            BindRows(rows);

            if (rows.Count == 0 && !string.IsNullOrWhiteSpace(_txtSearch.Text))
            {
                MessageBox.Show(this, "No doctors match your search.", "Search",
                    MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
        }
        catch (Exception ex)
        {
            ShowUnexpected(ex);
        }
    }

    private void BindRows(IReadOnlyList<DoctorListItem> rows)
    {
        _grid.DataSource = rows.ToList();
        ApplyHeaders();
        _lblCount.Text = $"{rows.Count} doctor(s)";
        _lblCount.Left = Math.Max(0, _lblCount.Parent!.ClientSize.Width - _lblCount.Width - 20);
    }

    private async Task SaveAsync()
    {
        ShowError(string.Empty);

        var doctor = new Doctor
        {
            DoctorId = _currentId ?? 0,
            FullName = _txtName.Text,
            Specialization = _txtSpecialization.Text,
            PhoneNumber = _txtPhone.Text,
            Email = _txtEmail.Text,
            DepartmentId = _cboDepartment.SelectedValue is int id ? id : 0
        };

        try
        {
            var result = await _service.SaveAsync(doctor, isNew: _currentId is null);
            if (!result.Success)
            {
                ShowError(result.ErrorMessage);
                return;
            }

            MessageBox.Show(this,
                _currentId is null
                    ? "Doctor added successfully."
                    : "Doctor information updated successfully.",
                "Saved", MessageBoxButtons.OK, MessageBoxIcon.Information);

            ClearForm();
            await RefreshGridAsync();
        }
        catch (Exception ex)
        {
            ShowUnexpected(ex);
        }
    }

    private async Task DeleteSelectedAsync()
    {
        if (_grid.CurrentRow?.DataBoundItem is not DoctorListItem doctor)
        {
            MessageBox.Show(this, "Select a doctor in the list first.", "Delete",
                MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return;
        }

        var confirm = MessageBox.Show(this,
            $"Delete doctor '{doctor.FullName}' (ID {doctor.DoctorId})?\n\n" +
            "This cannot be undone.",
            "Confirm Delete", MessageBoxButtons.YesNo, MessageBoxIcon.Warning);

        if (confirm != DialogResult.Yes)
        {
            return;
        }

        try
        {
            var result = await _service.DeleteAsync(doctor.DoctorId);
            if (!result.Success)
            {
                MessageBox.Show(this, result.ErrorMessage, "Cannot Delete",
                    MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            MessageBox.Show(this, "Doctor deleted successfully.", "Deleted",
                MessageBoxButtons.OK, MessageBoxIcon.Information);

            ClearForm();
            await RefreshGridAsync();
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
            MessageBox.Show(this, "Select a doctor in the list first.", "Edit",
                MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return;
        }

        LoadSelectedIntoForm();
        _txtName.Focus();
        _txtName.SelectAll();
    }

    // ------------------------------------------------------------ form state

    private void LoadSelectedIntoForm()
    {
        if (_grid.CurrentRow?.DataBoundItem is not DoctorListItem doctor)
        {
            return;
        }

        _currentId = doctor.DoctorId;
        _txtId.Text = doctor.DoctorId.ToString();
        _txtName.Text = doctor.FullName;
        _txtSpecialization.Text = doctor.Specialization;
        _txtPhone.Text = doctor.PhoneNumber;
        _txtEmail.Text = doctor.Email;

        if (_cboDepartment.DataSource is not null)
        {
            _cboDepartment.SelectedValue = doctor.DepartmentId;
        }

        ShowError(string.Empty);
    }

    private void ClearForm()
    {
        _currentId = null;
        _txtId.Text = "NEW";
        _txtName.Clear();
        _txtSpecialization.Clear();
        _txtPhone.Clear();
        _txtEmail.Clear();
        _cboDepartment.SelectedIndex = -1;
        ShowError(string.Empty);
        _txtName.Focus();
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
        grid.RowTemplate.Height = 30;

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
        SetHeader(nameof(DoctorListItem.DoctorId), "ID");
        SetHeader(nameof(DoctorListItem.FullName), "Full Name");
        SetHeader(nameof(DoctorListItem.Specialization), "Specialization");
        SetHeader(nameof(DoctorListItem.PhoneNumber), "Phone");
        SetHeader(nameof(DoctorListItem.Email), "E-mail");
        SetHeader(nameof(DoctorListItem.DepartmentName), "Department");

        // DepartmentId is needed for editing but must not be shown.
        if (_grid.Columns.Contains(nameof(DoctorListItem.DepartmentId)))
        {
            _grid.Columns[nameof(DoctorListItem.DepartmentId)].Visible = false;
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
