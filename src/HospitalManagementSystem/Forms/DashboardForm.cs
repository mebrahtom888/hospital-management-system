using HospitalManagementSystem.Services;
using HospitalManagementSystem.Utilities;
using Microsoft.Extensions.DependencyInjection;

namespace HospitalManagementSystem.Forms;

/// <summary>
/// Main window after login: sidebar navigation, summary cards, recent
/// appointments and recent payments. Closes with DialogResult.OK on logout
/// so the application returns to the login screen.
/// </summary>
public class DashboardForm : Form
{
    private readonly IDashboardService _dashboardService;
    private readonly IServiceProvider _services;

    private readonly Label _lblPatientsValue = new();
    private readonly Label _lblDoctorsValue = new();
    private readonly Label _lblAppointmentsValue = new();
    private readonly Label _lblAdmissionsValue = new();
    private readonly Label _lblStatus = new();
    private readonly DataGridView _gridAppointments = new();
    private readonly DataGridView _gridPayments = new();

    public DashboardForm(IDashboardService dashboardService, IServiceProvider services)
    {
        _dashboardService = dashboardService;
        _services = services;
        BuildUi();
    }

    private void BuildUi()
    {
        Text = "Hospital Management System - Dashboard";
        Size = new Size(1180, 760);
        // 740 keeps the fixed menu (10 items) clear of the bottom-anchored
        // account buttons even at the smallest allowed size.
        MinimumSize = new Size(1060, 740);
        StartPosition = FormStartPosition.CenterScreen;
        BackColor = AppTheme.Background;
        Font = new Font("Segoe UI", 9.5F);

        // ----- Content area (added first so the sidebar docks on top of it) ----
        var content = new Panel
        {
            Dock = DockStyle.Fill,
            Padding = new Padding(24, 20, 24, 20)
        };

        var lblTitle = new Label
        {
            Text = "Dashboard Overview",
            Font = new Font("Segoe UI", 18F, FontStyle.Bold),
            ForeColor = AppTheme.TextDark,
            AutoSize = true,
            Location = new Point(24, 18)
        };

        var lblDate = new Label
        {
            Text = DateTime.Now.ToString("dddd, dd MMMM yyyy"),
            Font = new Font("Segoe UI", 9.5F),
            ForeColor = AppTheme.TextMuted,
            AutoSize = true,
            Location = new Point(26, 52)
        };

        // ----- Summary cards ---------------------------------------------------
        var cards = new FlowLayoutPanel
        {
            Location = new Point(24, 88),
            Height = 120,
            FlowDirection = FlowDirection.LeftToRight,
            WrapContents = false
        };

        var cardPanels = new[]
        {
            CreateCard("Total Patients", _lblPatientsValue),
            CreateCard("Total Doctors", _lblDoctorsValue),
            CreateCard("Total Appointments", _lblAppointmentsValue),
            CreateCard("Current Admissions", _lblAdmissionsValue)
        };

        foreach (var card in cardPanels)
        {
            cards.Controls.Add(card);
        }

        // Cards share the available width so nothing is clipped when resizing.
        content.SizeChanged += (_, _) =>
        {
            const int gap = 16;
            var available = content.ClientSize.Width - 48 - (cardPanels.Length - 1) * gap;
            var width = Math.Max(160, available / cardPanels.Length);

            foreach (var card in cardPanels)
            {
                card.Width = width;
            }

            cards.Size = new Size(cardPanels.Length * (width + gap), 120);
        };

        // ----- Recent activity grids ------------------------------------------
        var gridPanel = new TableLayoutPanel
        {
            Location = new Point(24, 224),
            Size = new Size(900, 430),
            ColumnCount = 2,
            RowCount = 1,
            Anchor = AnchorStyles.Top | AnchorStyles.Bottom | AnchorStyles.Left | AnchorStyles.Right
        };
        gridPanel.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50F));
        gridPanel.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50F));
        gridPanel.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));

        gridPanel.Controls.Add(CreateGridSection("Recent Appointments", _gridAppointments), 0, 0);
        gridPanel.Controls.Add(CreateGridSection("Recent Payments", _gridPayments), 1, 0);

        ConfigureGrid(_gridAppointments);
        ConfigureGrid(_gridPayments);

        _lblStatus.Location = new Point(26, 664);
        _lblStatus.AutoSize = true;
        _lblStatus.ForeColor = AppTheme.TextMuted;
        _lblStatus.Anchor = AnchorStyles.Bottom | AnchorStyles.Left;
        _lblStatus.Text = "Loading dashboard data...";

        content.Controls.Add(lblTitle);
        content.Controls.Add(lblDate);
        content.Controls.Add(cards);
        content.Controls.Add(gridPanel);
        content.Controls.Add(_lblStatus);

        // ----- Sidebar ---------------------------------------------------------
        var sidebar = new Panel
        {
            Dock = DockStyle.Left,
            Width = 230,
            BackColor = AppTheme.Sidebar
        };

        var lblLogo = new Label
        {
            Text = "HMS",
            Font = new Font("Segoe UI", 24F, FontStyle.Bold),
            ForeColor = Color.White,
            AutoSize = true,
            Location = new Point(22, 22)
        };

        var lblHospital = new Label
        {
            Text = AppConfig.HospitalName,
            Font = new Font("Segoe UI", 9F),
            ForeColor = AppTheme.TextLight,
            Size = new Size(190, 44),
            Location = new Point(24, 62)
        };

        var lblMenuCaption = new Label
        {
            Text = "MENU",
            Font = new Font("Segoe UI", 8.5F, FontStyle.Bold),
            ForeColor = Color.FromArgb(140, 160, 190),
            AutoSize = true,
            Location = new Point(24, 124)
        };

        var btnDashboard = CreateNavButton("Dashboard", selected: true);
        btnDashboard.Location = new Point(14, 150);

        var btnPatients = CreateNavButton("Patients");
        btnPatients.Location = new Point(14, 202);
        btnPatients.Click += (_, _) => OpenPatients();

        var btnDoctors = CreateNavButton("Doctors");
        btnDoctors.Location = new Point(14, 254);
        btnDoctors.Click += (_, _) => OpenDoctors();

        var btnDepartments = CreateNavButton("Departments");
        btnDepartments.Location = new Point(14, 306);
        btnDepartments.Click += (_, _) => OpenDepartments();

        var btnAppointments = CreateNavButton("Appointments");
        btnAppointments.Location = new Point(14, 358);
        btnAppointments.Click += (_, _) => OpenAppointments();

        var btnAdmissions = CreateNavButton("Admissions");
        btnAdmissions.Location = new Point(14, 410);
        btnAdmissions.Click += (_, _) => OpenAdmissions();

        var btnBilling = CreateNavButton("Billing");
        btnBilling.Location = new Point(14, 462);
        btnBilling.Click += (_, _) => OpenBilling();

        var btnReports = CreateNavButton("Reports");
        btnReports.Location = new Point(14, 514);
        btnReports.Click += (_, _) => OpenReports();

        // Account administration is an Admin-only screen; the button is simply
        // hidden for Staff (the service enforces the rule regardless).
        var btnUsers = CreateNavButton("Users");
        btnUsers.Location = new Point(14, 566);
        btnUsers.Visible = Permissions.IsAdmin;
        btnUsers.Click += (_, _) => OpenUsers();

        var btnChangePassword = CreateNavButton("Change Password");
        btnChangePassword.Location = new Point(14, 0); // positioned after handle creation
        btnChangePassword.Anchor = AnchorStyles.Bottom | AnchorStyles.Left;
        btnChangePassword.Click += (_, _) => OpenChangePassword();

        var btnLogout = CreateNavButton("Logout");
        btnLogout.Location = new Point(14, 0); // positioned after handle creation
        btnLogout.Anchor = AnchorStyles.Bottom | AnchorStyles.Left;
        btnLogout.Click += BtnLogout_Click;

        var lblUser = new Label
        {
            Text = $"Signed in as\r\n{SessionManager.DisplayName}",
            Font = new Font("Segoe UI", 8.5F),
            ForeColor = AppTheme.TextLight,
            Size = new Size(200, 40),
            Location = new Point(24, 0), // positioned after handle creation
            Anchor = AnchorStyles.Bottom | AnchorStyles.Left
        };

        sidebar.Controls.Add(lblLogo);
        sidebar.Controls.Add(lblHospital);
        sidebar.Controls.Add(lblMenuCaption);
        sidebar.Controls.Add(btnDashboard);
        sidebar.Controls.Add(btnPatients);
        sidebar.Controls.Add(btnDoctors);
        sidebar.Controls.Add(btnDepartments);
        sidebar.Controls.Add(btnAppointments);
        sidebar.Controls.Add(btnAdmissions);
        sidebar.Controls.Add(btnBilling);
        sidebar.Controls.Add(btnReports);
        sidebar.Controls.Add(btnUsers);
        sidebar.Controls.Add(btnChangePassword);
        sidebar.Controls.Add(btnLogout);
        sidebar.Controls.Add(lblUser);

        // Position bottom-anchored sidebar items once the final size is known.
        // Layout from the bottom: Logout, Change Password, signed-in label.
        sidebar.SizeChanged += (_, _) =>
        {
            btnLogout.Location = new Point(14, sidebar.Height - 56);
            btnChangePassword.Location = new Point(14, sidebar.Height - 108);
            lblUser.Location = new Point(24, sidebar.Height - 156);
        };

        Controls.Add(content);
        Controls.Add(sidebar);   // added last -> docks first
        sidebar.BringToFront();
    }

    protected override async void OnShown(EventArgs e)
    {
        base.OnShown(e);
        await LoadDashboardAsync();
    }

    private async Task LoadDashboardAsync()
    {
        try
        {
            var stats = await _dashboardService.GetStatsAsync();

            _lblPatientsValue.Text = stats.TotalPatients.ToString("N0");
            _lblDoctorsValue.Text = stats.TotalDoctors.ToString("N0");
            _lblAppointmentsValue.Text = stats.TotalAppointments.ToString("N0");
            _lblAdmissionsValue.Text = stats.CurrentAdmissions.ToString("N0");

            _gridAppointments.DataSource = await _dashboardService.GetRecentAppointmentsAsync();
            _gridPayments.DataSource = await _dashboardService.GetRecentPaymentsAsync();

            SetHeader(_gridAppointments, nameof(RecentAppointmentDto.AppointmentDateTime), "Date / Time", "yyyy-MM-dd HH:mm");
            SetHeader(_gridAppointments, nameof(RecentAppointmentDto.PatientName), "Patient");
            SetHeader(_gridAppointments, nameof(RecentAppointmentDto.DoctorName), "Doctor");
            SetHeader(_gridAppointments, nameof(RecentAppointmentDto.Status), "Status");

            SetHeader(_gridPayments, nameof(RecentPaymentDto.PaymentDate), "Date", "yyyy-MM-dd");
            SetHeader(_gridPayments, nameof(RecentPaymentDto.PatientName), "Patient");
            SetHeader(_gridPayments, nameof(RecentPaymentDto.ServiceDescription), "Service");
            SetHeader(_gridPayments, nameof(RecentPaymentDto.AmountPaid), "Amount", "N2");
            SetHeader(_gridPayments, nameof(RecentPaymentDto.PaymentMethod), "Method");

            _lblStatus.Text = $"Data refreshed at {DateTime.Now:HH:mm:ss}";
        }
        catch (Exception ex)
        {
            AppLogger.LogError("UI (DashboardForm)", ex);
            _lblStatus.Text = "Dashboard data could not be loaded.";
            MessageBox.Show(
                this,
                $"Unable to load dashboard data:\n\n{ex.Message}",
                "Database Error",
                MessageBoxButtons.OK,
                MessageBoxIcon.Error);
        }
    }

    /// <summary>
    /// Opens a module form with its own dependency scope, so each form gets a
    /// fresh DbContext that is disposed as soon as the form closes.
    /// </summary>
    private void OpenPatients()
    {
        using var scope = _services.CreateScope();
        var service = scope.ServiceProvider.GetRequiredService<IPatientService>();
        using var form = new PatientForm(service);
        form.ShowDialog(this);
    }

    private void OpenDoctors()
    {
        using var scope = _services.CreateScope();
        var service = scope.ServiceProvider.GetRequiredService<IDoctorService>();
        using var form = new DoctorForm(service);
        form.ShowDialog(this);
    }

    private void OpenDepartments()
    {
        using var scope = _services.CreateScope();
        var service = scope.ServiceProvider.GetRequiredService<IDepartmentService>();
        using var form = new DepartmentForm(service);
        form.ShowDialog(this);
    }

    private void OpenAppointments()
    {
        using var scope = _services.CreateScope();
        var service = scope.ServiceProvider.GetRequiredService<IAppointmentService>();
        using var form = new AppointmentForm(service);
        form.ShowDialog(this);
    }

    private void OpenAdmissions()
    {
        using var scope = _services.CreateScope();
        var service = scope.ServiceProvider.GetRequiredService<IAdmissionService>();
        using var form = new AdmissionForm(service);
        form.ShowDialog(this);
    }

    private void OpenBilling()
    {
        using var scope = _services.CreateScope();
        var service = scope.ServiceProvider.GetRequiredService<IBillService>();
        using var form = new BillingForm(service);
        form.ShowDialog(this);
    }

    private void OpenReports()
    {
        using var scope = _services.CreateScope();
        var service = scope.ServiceProvider.GetRequiredService<IReportService>();
        using var form = new ReportsForm(service);
        form.ShowDialog(this);
    }

    private void OpenUsers()
    {
        using var scope = _services.CreateScope();
        var service = scope.ServiceProvider.GetRequiredService<IUserService>();
        using var form = new UserForm(service);
        form.ShowDialog(this);
    }

    private void OpenChangePassword()
    {
        using var scope = _services.CreateScope();
        var service = scope.ServiceProvider.GetRequiredService<IUserService>();
        using var form = new ChangePasswordForm(service);
        form.ShowDialog(this);
    }

    private void BtnLogout_Click(object? sender, EventArgs e)
    {
        var answer = MessageBox.Show(
            this,
            "Are you sure you want to log out?",
            "Confirm Logout",
            MessageBoxButtons.YesNo,
            MessageBoxIcon.Question);

        if (answer != DialogResult.Yes)
        {
            return;
        }

        SessionManager.Clear();
        DialogResult = DialogResult.OK;
        Close();
    }

    // ----- UI helpers ---------------------------------------------------------

    private static Panel CreateCard(string title, Label valueLabel)
    {
        var card = new Panel
        {
            Size = new Size(210, 110),
            Margin = new Padding(0, 0, 16, 0),
            BackColor = AppTheme.Surface
        };

        var lblTitle = new Label
        {
            Text = title,
            Font = new Font("Segoe UI", 9.5F),
            ForeColor = AppTheme.TextMuted,
            AutoSize = true,
            Location = new Point(16, 16)
        };

        valueLabel.Text = "-";
        valueLabel.Font = new Font("Segoe UI", 26F, FontStyle.Bold);
        valueLabel.ForeColor = AppTheme.Primary;
        valueLabel.AutoSize = true;
        valueLabel.Location = new Point(14, 50);

        card.Controls.Add(lblTitle);
        card.Controls.Add(valueLabel);
        return card;
    }

    private static Panel CreateGridSection(string title, DataGridView grid)
    {
        var section = new Panel { Dock = DockStyle.Fill, Padding = new Padding(0, 0, 16, 0) };

        var lblTitle = new Label
        {
            Text = title,
            Font = new Font("Segoe UI", 11F, FontStyle.Bold),
            ForeColor = AppTheme.TextDark,
            Dock = DockStyle.Top,
            Height = 30
        };

        grid.Dock = DockStyle.Fill;

        section.Controls.Add(grid);
        section.Controls.Add(lblTitle);
        return section;
    }

    private static Button CreateNavButton(string text, bool selected = false)
    {
        return new Button
        {
            Text = text,
            Size = new Size(202, 44),
            FlatStyle = FlatStyle.Flat,
            ForeColor = Color.White,
            BackColor = selected ? AppTheme.Accent : AppTheme.Sidebar,
            Font = new Font("Segoe UI", 10F, selected ? FontStyle.Bold : FontStyle.Regular),
            TextAlign = ContentAlignment.MiddleLeft,
            Padding = new Padding(12, 0, 0, 0),
            Cursor = Cursors.Hand,
            TabStop = false
        };
    }

    private static void ConfigureGrid(DataGridView grid)
    {
        grid.ReadOnly = true;
        grid.AllowUserToAddRows = false;
        grid.AllowUserToDeleteRows = false;
        grid.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
        grid.MultiSelect = false;
        grid.RowHeadersVisible = false;
        grid.BackgroundColor = AppTheme.Surface;
        grid.BorderStyle = BorderStyle.None;
        grid.EnableHeadersVisualStyles = false;
        grid.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;
        grid.RowTemplate.Height = 30;

        grid.ColumnHeadersDefaultCellStyle.BackColor = AppTheme.SurfaceAlt;
        grid.ColumnHeadersDefaultCellStyle.ForeColor = AppTheme.TextDark;
        grid.ColumnHeadersDefaultCellStyle.Font = new Font("Segoe UI", 9F, FontStyle.Bold);
        grid.ColumnHeadersDefaultCellStyle.Padding = new Padding(6, 0, 6, 0);

        grid.DefaultCellStyle.BackColor = AppTheme.Surface;
        grid.DefaultCellStyle.ForeColor = AppTheme.TextDark;
        grid.DefaultCellStyle.Font = new Font("Segoe UI", 9F);
        grid.DefaultCellStyle.Padding = new Padding(6, 0, 6, 0);
        grid.DefaultCellStyle.SelectionBackColor = Color.FromArgb(200, 220, 240);
        grid.DefaultCellStyle.SelectionForeColor = AppTheme.TextDark;

        grid.AlternatingRowsDefaultCellStyle.BackColor = AppTheme.SurfaceAlt;
    }

    private static void SetHeader(DataGridView grid, string columnName, string header, string? format = null)
    {
        if (!grid.Columns.Contains(columnName))
        {
            return;
        }

        var column = grid.Columns[columnName];
        column.HeaderText = header;
        column.SortMode = DataGridViewColumnSortMode.NotSortable;

        if (format is not null)
        {
            column.DefaultCellStyle.Format = format;
        }
    }
}
