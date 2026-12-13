using HospitalManagementSystem.Models;
using HospitalManagementSystem.Services;
using HospitalManagementSystem.Utilities;

namespace HospitalManagementSystem.Forms;

/// <summary>
/// Admission management screen: admit patients, edit active stays and
/// discharge them. Enforces one active admission per patient and keeps
/// discharged rows read-only (historical records).
/// </summary>
public class AdmissionForm : Form
{
    private readonly IAdmissionService _service;

    private readonly TextBox _txtId = new();
    private readonly ComboBox _cboPatient = new();
    private readonly DateTimePicker _dtpAdmission = new();
    private readonly DateTimePicker _dtpDischarge = new();
    private readonly TextBox _txtWard = new();
    private readonly TextBox _txtRoom = new();
    private readonly TextBox _txtStatus = new();
    private readonly TextBox _txtNotes = new();
    private readonly Label _lblError = new();

    private readonly TextBox _txtSearch = new();
    private readonly Label _lblCount = new();
    private readonly DataGridView _grid = new();

    private int? _currentId;

    public AdmissionForm(IAdmissionService service)
    {
        _service = service;
        BuildUi();
    }

    private void BuildUi()
    {
        Text = "Hospital Management System - Admissions";
        Size = new Size(1240, 800);
        MinimumSize = new Size(1040, 740);
        StartPosition = FormStartPosition.CenterParent;
        BackColor = AppTheme.Background;
        Font = new Font("Segoe UI", 9.5F);

        // ---------------------------------------------------------------- header
        var header = new Panel { Dock = DockStyle.Top, Height = 60, BackColor = AppTheme.Surface };

        var lblTitle = new Label
        {
            Text = "Admission Management",
            Font = new Font("Segoe UI", 16F, FontStyle.Bold),
            ForeColor = AppTheme.TextDark,
            AutoSize = true,
            Location = new Point(20, 16)
        };

        var lblRule = new Label
        {
            Text = "Rule: one active admission per patient - discharge first to re-admit",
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
        _txtSearch.PlaceholderText = "Patient, ward, room or status";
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
        _lblCount.Location = new Point(900, 19);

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

        var btnDischarge = CreateButton("Discharge", 236, 8, 110, 34, AppTheme.Surface, AppTheme.Primary);
        btnDischarge.FlatAppearance.BorderColor = AppTheme.Border;
        btnDischarge.Click += async (_, _) => await DischargeSelectedAsync();

        var btnSave = CreateButton("Save", 356, 8, 104, 34, AppTheme.Primary, Color.White);
        btnSave.Font = new Font("Segoe UI", 9.5F, FontStyle.Bold);
        btnSave.Click += async (_, _) => await SaveAsync();

        var btnCancel = CreateButton("Cancel", 470, 8, 104, 34, AppTheme.Surface, AppTheme.TextDark);
        btnCancel.FlatAppearance.BorderColor = AppTheme.Border;
        btnCancel.Click += (_, _) => ClearForm();

        var btnRefresh = CreateButton("Refresh", 0, 8, 104, 34, AppTheme.Surface, AppTheme.TextDark);
        btnRefresh.FlatAppearance.BorderColor = AppTheme.Border;
        btnRefresh.Anchor = AnchorStyles.Top | AnchorStyles.Right;
        btnRefresh.Click += async (_, _) => await RefreshGridAsync();

        toolbar.Controls.Add(btnAdd);
        toolbar.Controls.Add(btnEdit);
        toolbar.Controls.Add(btnDischarge);
        toolbar.Controls.Add(btnSave);
        toolbar.Controls.Add(btnCancel);
        toolbar.Controls.Add(btnRefresh);
        toolbar.Resize += (_, _) => btnRefresh.Left = toolbar.ClientSize.Width - btnRefresh.Width - 16;

        // ----------------------------------------------------------- input area
        var inputPanel = new Panel { Dock = DockStyle.Left, Width = 380, BackColor = AppTheme.Surface };

        inputPanel.Controls.Add(CreateFieldLabel("Admission ID", 10));
        _txtId.Location = new Point(16, 30);
        _txtId.Size = new Size(348, 27);
        _txtId.ReadOnly = true;
        _txtId.BackColor = AppTheme.SurfaceAlt;
        _txtId.Text = "NEW";
        inputPanel.Controls.Add(_txtId);

        inputPanel.Controls.Add(CreateFieldLabel("Patient *", 66));
        _cboPatient.Location = new Point(16, 86);
        _cboPatient.Size = new Size(348, 30);
        _cboPatient.DropDownStyle = ComboBoxStyle.DropDownList;
        _cboPatient.DisplayMember = nameof(SelectionOption.Name);
        _cboPatient.ValueMember = nameof(SelectionOption.Id);
        inputPanel.Controls.Add(_cboPatient);

        inputPanel.Controls.Add(CreateFieldLabel("Admission Date *", 122));
        _dtpAdmission.Location = new Point(16, 142);
        _dtpAdmission.Size = new Size(348, 30);
        _dtpAdmission.Format = DateTimePickerFormat.Custom;
        _dtpAdmission.CustomFormat = "yyyy-MM-dd";
        _dtpAdmission.MinDate = new DateTime(1900, 1, 1);
        _dtpAdmission.MaxDate = new DateTime(2100, 12, 31);
        inputPanel.Controls.Add(_dtpAdmission);

        inputPanel.Controls.Add(CreateFieldLabel("Discharge Date (used by the Discharge button)", 178));
        _dtpDischarge.Location = new Point(16, 198);
        _dtpDischarge.Size = new Size(348, 30);
        _dtpDischarge.Format = DateTimePickerFormat.Custom;
        _dtpDischarge.CustomFormat = "yyyy-MM-dd";
        _dtpDischarge.MinDate = new DateTime(1900, 1, 1);
        _dtpDischarge.MaxDate = new DateTime(2100, 12, 31);
        inputPanel.Controls.Add(_dtpDischarge);

        inputPanel.Controls.Add(CreateFieldLabel("Ward *", 234));
        _txtWard.Location = new Point(16, 254);
        _txtWard.Size = new Size(348, 27);
        _txtWard.MaxLength = 50;
        inputPanel.Controls.Add(_txtWard);

        inputPanel.Controls.Add(CreateFieldLabel("Room Number *", 278));
        _txtRoom.Location = new Point(16, 298);
        _txtRoom.Size = new Size(348, 27);
        _txtRoom.MaxLength = 20;
        inputPanel.Controls.Add(_txtRoom);

        inputPanel.Controls.Add(CreateFieldLabel("Status", 334));
        _txtStatus.Location = new Point(16, 354);
        _txtStatus.Size = new Size(348, 27);
        _txtStatus.ReadOnly = true;
        _txtStatus.BackColor = AppTheme.SurfaceAlt;
        _txtStatus.Text = "Not admitted";
        inputPanel.Controls.Add(_txtStatus);

        inputPanel.Controls.Add(CreateFieldLabel("Notes", 390));
        _txtNotes.Location = new Point(16, 410);
        _txtNotes.Size = new Size(348, 56);
        _txtNotes.Multiline = true;
        _txtNotes.ScrollBars = ScrollBars.Vertical;
        _txtNotes.MaxLength = 500;
        inputPanel.Controls.Add(_txtNotes);

        var lblNote = new Label
        {
            Text = "Discharged admissions are read-only history.",
            AutoSize = false,
            Size = new Size(348, 20),
            Location = new Point(16, 472),
            ForeColor = AppTheme.TextMuted,
            Font = new Font("Segoe UI", 8.5F)
        };
        inputPanel.Controls.Add(lblNote);

        _lblError.Location = new Point(16, 496);
        _lblError.Size = new Size(348, 76);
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

        ClearForm();
    }

    protected override async void OnShown(EventArgs e)
    {
        base.OnShown(e);
        await LoadPatientsAsync();
        await RefreshGridAsync();
    }

    // ------------------------------------------------------------- operations

    private async Task LoadPatientsAsync()
    {
        try
        {
            var patients = await _service.GetPatientsAsync();
            _cboPatient.DataSource = patients.ToList();
            _cboPatient.SelectedIndex = -1;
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
                MessageBox.Show(this, "No admissions match your search.", "Search",
                    MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
        }
        catch (Exception ex)
        {
            ShowUnexpected(ex);
        }
    }

    private void BindRows(IReadOnlyList<AdmissionListItem> rows)
    {
        _grid.DataSource = rows.ToList();
        ApplyHeaders();
        _lblCount.Text = $"{rows.Count} admission(s)";
        _lblCount.Left = Math.Max(0, _lblCount.Parent!.ClientSize.Width - _lblCount.Width - 20);
    }

    private async Task SaveAsync()
    {
        ShowError(string.Empty);

        var admission = new Admission
        {
            AdmissionId = _currentId ?? 0,
            PatientId = _cboPatient.SelectedValue is int patientId ? patientId : 0,
            AdmissionDate = _dtpAdmission.Value.Date + DateTime.Now.TimeOfDay,
            DischargeDate = null,
            Ward = _txtWard.Text,
            RoomNumber = _txtRoom.Text,
            Notes = _txtNotes.Text
        };

        try
        {
            var result = await _service.SaveAsync(admission, isNew: _currentId is null);
            if (!result.Success)
            {
                ShowError(result.ErrorMessage);
                return;
            }

            MessageBox.Show(this,
                _currentId is null
                    ? "Patient admitted successfully."
                    : "Admission updated successfully.",
                "Saved", MessageBoxButtons.OK, MessageBoxIcon.Information);

            ClearForm();
            await RefreshGridAsync();
        }
        catch (Exception ex)
        {
            ShowUnexpected(ex);
        }
    }

    private async Task DischargeSelectedAsync()
    {
        if (_grid.CurrentRow?.DataBoundItem is not AdmissionListItem admission)
        {
            MessageBox.Show(this, "Select an admission in the list first.", "Discharge",
                MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return;
        }

        var confirm = MessageBox.Show(this,
            $"Discharge '{admission.PatientName}' " +
            $"({admission.Ward}, room {admission.RoomNumber}) on " +
            $"{_dtpDischarge.Value:yyyy-MM-dd}?\n\n" +
            "The stay becomes a historical record.",
            "Confirm Discharge", MessageBoxButtons.YesNo, MessageBoxIcon.Question);

        if (confirm != DialogResult.Yes)
        {
            return;
        }

        try
        {
            var result = await _service.DischargeAsync(admission.AdmissionId, _dtpDischarge.Value);
            if (!result.Success)
            {
                MessageBox.Show(this, result.ErrorMessage, "Cannot Discharge",
                    MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            MessageBox.Show(this, "Patient discharged successfully.", "Discharged",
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
            MessageBox.Show(this, "Select an admission in the list first.", "Edit",
                MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return;
        }

        LoadSelectedIntoForm();
        _cboPatient.Focus();
    }

    // ------------------------------------------------------------ form state

    private void LoadSelectedIntoForm()
    {
        if (_grid.CurrentRow?.DataBoundItem is not AdmissionListItem admission)
        {
            return;
        }

        _currentId = admission.AdmissionId;
        _txtId.Text = admission.AdmissionId.ToString();
        _cboPatient.SelectedValue = admission.PatientId;
        _dtpAdmission.Value = admission.AdmissionDate.Date;
        _dtpDischarge.Value = admission.DischargeDate?.Date ?? DateTime.Today;
        _txtWard.Text = admission.Ward;
        _txtRoom.Text = admission.RoomNumber;
        _txtStatus.Text = admission.Status;
        _txtNotes.Text = admission.Notes ?? string.Empty;
        ShowError(string.Empty);
    }

    private void ClearForm()
    {
        _currentId = null;
        _txtId.Text = "NEW";
        _cboPatient.SelectedIndex = -1;
        _dtpAdmission.Value = DateTime.Today;
        _dtpDischarge.Value = DateTime.Today;
        _txtWard.Clear();
        _txtRoom.Clear();
        _txtStatus.Text = "Not admitted";
        _txtNotes.Clear();
        ShowError(string.Empty);
        _cboPatient.Focus();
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
        SetHeader(nameof(AdmissionListItem.AdmissionId), "ID");
        SetHeader(nameof(AdmissionListItem.PatientName), "Patient");
        SetHeader(nameof(AdmissionListItem.AdmissionDate), "Admitted", "yyyy-MM-dd");
        SetHeader(nameof(AdmissionListItem.DischargeDate), "Discharged", "yyyy-MM-dd");
        SetHeader(nameof(AdmissionListItem.Ward), "Ward");
        SetHeader(nameof(AdmissionListItem.RoomNumber), "Room");
        SetHeader(nameof(AdmissionListItem.Status), "Status");
        SetHeader(nameof(AdmissionListItem.Notes), "Notes");

        foreach (var hidden in new[] { nameof(AdmissionListItem.PatientId), nameof(AdmissionListItem.IsActive) })
        {
            if (_grid.Columns.Contains(hidden))
            {
                _grid.Columns[hidden].Visible = false;
            }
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
