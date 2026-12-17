using HospitalManagementSystem.Services;
using HospitalManagementSystem.Utilities;
using Microsoft.Extensions.DependencyInjection;
using System.Runtime.InteropServices;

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
    private Button _btnRefresh = null!;

    public DashboardForm(IDashboardService dashboardService, IServiceProvider services)
    {
        _dashboardService = dashboardService;
        _services = services;
        BuildUi();
    }

    private void BuildUi()
    {
        Text = "Hospital Management System - Dashboard";
        Size = new Size(1240, 800);
        MinimumSize = new Size(1120, 740);
        StartPosition = FormStartPosition.CenterScreen;
        BackColor = AppTheme.Background;
        Font = new Font("Segoe UI", 9.5F);

        // ---- Border: borderless + rounded + custom title bar (works on all laptops) ----
        FormBorderStyle = FormBorderStyle.None;
        DoubleBuffered = true;
        Padding = new Padding(1);

        void ApplyRoundedRegion()
        {
            const int radius = 14;
            using var path = new System.Drawing.Drawing2D.GraphicsPath();
            var r = new Rectangle(0, 0, Width - 1, Height - 1);
            int d = radius * 2;
            path.AddArc(r.X, r.Y, d, d, 180, 90);
            path.AddArc(r.Right - d, r.Y, d, d, 270, 90);
            path.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90);
            path.AddArc(r.X, r.Bottom - d, d, d, 90, 90);
            path.CloseFigure();
            Region = new Region(path);
        }
        ApplyRoundedRegion();
        Resize += (_, _) => ApplyRoundedRegion();

        // ---- Shell container below title bar ----
        var shell = new Panel
        {
            Dock = DockStyle.Fill,
            BackColor = AppTheme.Background
        };

        // ---- Custom title bar ----
        var titleBar = new Panel
        {
            Dock = DockStyle.Top,
            Height = 44,
            BackColor = AppTheme.Primary
        };
        titleBar.MouseDown += titleBar_MouseDown;
        titleBar.MouseDoubleClick += (_, _) =>
            WindowState = WindowState == FormWindowState.Maximized
                ? FormWindowState.Normal
                : FormWindowState.Maximized;

        var lblWindowTitle = new Label
        {
            Text = "Hospital Management System",
            Font = new Font("Segoe UI", 10F, FontStyle.Bold),
            ForeColor = Color.White,
            AutoSize = true,
            Location = new Point(18, 11)
        };
        lblWindowTitle.MouseDown += titleBar_MouseDown;

        var btnMin = CreateWindowButton("—");
        btnMin.Location = new Point(0, 0);
        btnMin.Anchor = AnchorStyles.Top | AnchorStyles.Right;
        btnMin.Click += (_, _) => WindowState = FormWindowState.Minimized;

        var btnMax = CreateWindowButton("□");
        btnMax.Location = new Point(0, 0);
        btnMax.Anchor = AnchorStyles.Top | AnchorStyles.Right;
        btnMax.Click += (_, _) =>
            WindowState = WindowState == FormWindowState.Maximized
                ? FormWindowState.Normal
                : FormWindowState.Maximized;

        var btnClose = CreateWindowButton("✕");
        btnClose.Location = new Point(0, 0);
        btnClose.Anchor = AnchorStyles.Top | AnchorStyles.Right;
        btnClose.BackColor = Color.Transparent;
        btnClose.Click += (_, _) => Close();

        titleBar.SizeChanged += (_, _) =>
        {
            btnClose.Location = new Point(titleBar.Width - 46, 0);
            btnMax.Location = new Point(titleBar.Width - 92, 0);
            btnMin.Location = new Point(titleBar.Width - 138, 0);
        };

        titleBar.Controls.Add(lblWindowTitle);
        titleBar.Controls.Add(btnMin);
        titleBar.Controls.Add(btnMax);
        titleBar.Controls.Add(btnClose);

        // ---- Sidebar ----
        var sidebar = new Panel
        {
            Dock = DockStyle.Left,
            Width = 240,
            BackColor = AppTheme.Sidebar
        };

        var lblLogo = new Label
        {
            Text = "HMS",
            Font = new Font("Segoe UI", 22F, FontStyle.Bold),
            ForeColor = Color.White,
            AutoSize = true,
            Location = new Point(20, 18)
        };

        var lblHospital = new Label
        {
            Text = AppConfig.HospitalName,
            Font = new Font("Segoe UI", 8.5F),
            ForeColor = AppTheme.TextLight,
            AutoSize = false,
            Size = new Size(200, 38),
            Location = new Point(22, 58)
        };

        var lblMenuCaption = new Label
        {
            Text = "MENU",
            Font = new Font("Segoe UI", 8.5F, FontStyle.Bold),
            ForeColor = Color.FromArgb(140, 160, 190),
            AutoSize = true,
            Location = new Point(22, 108)
        };

        int navWidth = 212;
        int navHeight = 40;
        int navX = 14;
        int navY = 132;
        int navStep = 46;

        var btnDashboard = CreateNavButton("Dashboard", navWidth, navHeight, selected: true);
        btnDashboard.Location = new Point(navX, navY);
        btnDashboard.Click += async (_, _) => await LoadDashboardAsync();

        var btnPatients = CreateNavButton("Patients", navWidth, navHeight);
        btnPatients.Location = new Point(navX, navY + navStep * 1);
        btnPatients.Click += (_, _) => OpenPatients();

        var btnDoctors = CreateNavButton("Doctors", navWidth, navHeight);
        btnDoctors.Location = new Point(navX, navY + navStep * 2);
        btnDoctors.Click += (_, _) => OpenDoctors();

        var btnDepartments = CreateNavButton("Departments", navWidth, navHeight);
        btnDepartments.Location = new Point(navX, navY + navStep * 3);
        btnDepartments.Click += (_, _) => OpenDepartments();

        var btnAppointments = CreateNavButton("Appointments", navWidth, navHeight);
        btnAppointments.Location = new Point(navX, navY + navStep * 4);
        btnAppointments.Click += (_, _) => OpenAppointments();

        var btnAdmissions = CreateNavButton("Admissions", navWidth, navHeight);
        btnAdmissions.Location = new Point(navX, navY + navStep * 5);
        btnAdmissions.Click += (_, _) => OpenAdmissions();

        var btnBilling = CreateNavButton("Billing", navWidth, navHeight);
        btnBilling.Location = new Point(navX, navY + navStep * 6);
        btnBilling.Click += (_, _) => OpenBilling();

        var btnReports = CreateNavButton("Reports", navWidth, navHeight);
        btnReports.Location = new Point(navX, navY + navStep * 7);
        btnReports.Click += (_, _) => OpenReports();

        var btnUsers = CreateNavButton("Users", navWidth, navHeight);
        btnUsers.Location = new Point(navX, navY + navStep * 8);
        btnUsers.Visible = Permissions.IsAdmin;
        btnUsers.Click += (_, _) => OpenUsers();

        var btnChangePassword = CreateNavButton("Change Password", navWidth, navHeight);
        btnChangePassword.Location = new Point(navX, 0);
        btnChangePassword.Anchor = AnchorStyles.Bottom | AnchorStyles.Left;
        btnChangePassword.Click += (_, _) => OpenChangePassword();

        var btnLogout = CreateNavButton("Logout", navWidth, navHeight);
        btnLogout.Location = new Point(navX, 0);
        btnLogout.Anchor = AnchorStyles.Bottom | AnchorStyles.Left;
        btnLogout.Click += BtnLogout_Click;

        var lblUser = new Label
        {
            Text = $"Signed in as\r\n{SessionManager.DisplayName}",
            Font = new Font("Segoe UI", 8.5F),
            ForeColor = AppTheme.TextLight,
            Size = new Size(200, 42),
            Location = new Point(22, 0),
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

        sidebar.SizeChanged += (_, _) =>
        {
            btnLogout.Location = new Point(navX, sidebar.Height - 50);
            btnChangePassword.Location = new Point(navX, sidebar.Height - 98);
            lblUser.Location = new Point(22, sidebar.Height - 150);
        };

        // ---- Content area ----
        var content = new Panel
        {
            Dock = DockStyle.Fill,
            Padding = new Padding(24, 18, 24, 16),
            BackColor = AppTheme.Background
        };

        var headerPanel = new Panel
        {
            Dock = DockStyle.Top,
            Height = 62,
            BackColor = AppTheme.Background
        };

        var lblTitle = new Label
        {
            Text = "Dashboard Overview",
            Font = new Font("Segoe UI", 18F, FontStyle.Bold),
            ForeColor = AppTheme.TextDark,
            AutoSize = true,
            Location = new Point(0, 0)
        };

        var lblDate = new Label
        {
            Text = DateTime.Now.ToString("dddd, dd MMMM yyyy"),
            Font = new Font("Segoe UI", 9.5F),
            ForeColor = AppTheme.TextMuted,
            AutoSize = true,
            Location = new Point(2, 34)
        };

        // Manual refresh button aligned to the right of the header
        _btnRefresh = new Button
        {
            Text = "↻  Refresh",
            Size = new Size(110, 34),
            FlatStyle = FlatStyle.Flat,
            BackColor = AppTheme.Primary,
            ForeColor = Color.White,
            Font = new Font("Segoe UI", 9.5F, FontStyle.Bold),
            Cursor = Cursors.Hand,
            Anchor = AnchorStyles.Top | AnchorStyles.Right,
            Location = new Point(headerPanel.Width - 110, 8)
        };
        _btnRefresh.FlatAppearance.BorderSize = 0;
        _btnRefresh.Click += async (_, _) => await LoadDashboardAsync();

        headerPanel.SizeChanged += (_, _) =>
        {
            _btnRefresh.Location = new Point(Math.Max(0, headerPanel.Width - _btnRefresh.Width), 8);
        };

        headerPanel.Controls.Add(lblTitle);
        headerPanel.Controls.Add(lblDate);
        headerPanel.Controls.Add(_btnRefresh);

        // Summary cards row
        var cards = new FlowLayoutPanel
        {
            Dock = DockStyle.Top,
            Height = 112,
            FlowDirection = FlowDirection.LeftToRight,
            WrapContents = false,
            AutoScroll = false,
            Padding = new Padding(0, 4, 0, 0),
            BackColor = AppTheme.Background
        };

        var cardPanels = new[]
        {
            CreateCard("Total Patients", _lblPatientsValue),
            CreateCard("Total Doctors", _lblDoctorsValue),
            CreateCard("Total Appointments", _lblAppointmentsValue),
            CreateCard("Current Admissions", _lblAdmissionsValue)
        };

        foreach (var card in cardPanels) cards.Controls.Add(card);

        cards.SizeChanged += (_, _) =>
        {
            const int gap = 16;
            var available = cards.ClientSize.Width - (cardPanels.Length - 1) * gap;
            var width = Math.Max(170, available / cardPanels.Length);
            foreach (var card in cardPanels)
            {
                card.Width = width;
                card.Height = 100;
            }
        };

        // Recent activity grids
        var gridPanel = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 2,
            RowCount = 1,
            BackColor = AppTheme.Background,
            Padding = new Padding(0, 14, 0, 0)
        };
        gridPanel.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50F));
        gridPanel.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50F));
        gridPanel.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));

        gridPanel.Controls.Add(CreateGridSection("Recent Appointments", _gridAppointments, rightGap: 12), 0, 0);
        gridPanel.Controls.Add(CreateGridSection("Recent Payments", _gridPayments, rightGap: 0), 1, 0);

        ConfigureGrid(_gridAppointments);
        ConfigureGrid(_gridPayments);

        // Status bar
        var statusPanel = new Panel
        {
            Dock = DockStyle.Bottom,
            Height = 28,
            BackColor = AppTheme.Background
        };

        _lblStatus.Dock = DockStyle.Left;
        _lblStatus.AutoSize = true;
        _lblStatus.ForeColor = AppTheme.TextMuted;
        _lblStatus.Text = "Loading dashboard data...";
        _lblStatus.TextAlign = ContentAlignment.MiddleLeft;

        statusPanel.Controls.Add(_lblStatus);

        content.Controls.Add(gridPanel);
        content.Controls.Add(statusPanel);
        content.Controls.Add(cards);
        content.Controls.Add(headerPanel);

        shell.Controls.Add(content);
        shell.Controls.Add(sidebar);

        Controls.Add(shell);
        Controls.Add(titleBar);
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
            if (_btnRefresh is not null)
            {
                _btnRefresh.Enabled = false;
                _btnRefresh.Text = "Refreshing...";
            }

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
        finally
        {
            if (_btnRefresh is not null)
            {
                _btnRefresh.Enabled = true;
                _btnRefresh.Text = "↻  Refresh";
            }
        }
    }

    private async void OpenPatients()
    {
        using var scope = _services.CreateScope();
        var service = scope.ServiceProvider.GetRequiredService<IPatientService>();
        using var form = new PatientForm(service);
        form.ShowDialog(this);
        await LoadDashboardAsync();
    }

    private async void OpenDoctors()
    {
        using var scope = _services.CreateScope();
        var service = scope.ServiceProvider.GetRequiredService<IDoctorService>();
        using var form = new DoctorForm(service);
        form.ShowDialog(this);
        await LoadDashboardAsync();
    }

    private async void OpenDepartments()
    {
        using var scope = _services.CreateScope();
        var service = scope.ServiceProvider.GetRequiredService<IDepartmentService>();
        using var form = new DepartmentForm(service);
        form.ShowDialog(this);
        await LoadDashboardAsync();
    }

    private async void OpenAppointments()
    {
        using var scope = _services.CreateScope();
        var service = scope.ServiceProvider.GetRequiredService<IAppointmentService>();
        using var form = new AppointmentForm(service);
        form.ShowDialog(this);
        await LoadDashboardAsync();
    }

    private async void OpenAdmissions()
    {
        using var scope = _services.CreateScope();
        var service = scope.ServiceProvider.GetRequiredService<IAdmissionService>();
        using var form = new AdmissionForm(service);
        form.ShowDialog(this);
        await LoadDashboardAsync();
    }

    private async void OpenBilling()
    {
        using var scope = _services.CreateScope();
        var service = scope.ServiceProvider.GetRequiredService<IBillService>();
        using var form = new BillingForm(service);
        form.ShowDialog(this);
        await LoadDashboardAsync();
    }

    private async void OpenReports()
    {
        using var scope = _services.CreateScope();
        var service = scope.ServiceProvider.GetRequiredService<IReportService>();
        using var form = new ReportsForm(service);
        form.ShowDialog(this);
        await LoadDashboardAsync();
    }

    private async void OpenUsers()
    {
        using var scope = _services.CreateScope();
        var service = scope.ServiceProvider.GetRequiredService<IUserService>();
        using var form = new UserForm(service);
        form.ShowDialog(this);
        await LoadDashboardAsync();
    }

    private async void OpenChangePassword()
    {
        using var scope = _services.CreateScope();
        var service = scope.ServiceProvider.GetRequiredService<IUserService>();
        using var form = new ChangePasswordForm(service);
        form.ShowDialog(this);
        await LoadDashboardAsync();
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

    private void titleBar_MouseDown(object? sender, MouseEventArgs e)
    {
        if (e.Button == MouseButtons.Left && WindowState != FormWindowState.Maximized)
        {
            ReleaseCapture();
            SendMessage(Handle, 0xA1, 0x2, 0);
        }
    }

    [DllImport("user32.dll")]
    private static extern bool ReleaseCapture();

    [DllImport("user32.dll")]
    private static extern int SendMessage(IntPtr hWnd, int msg, int wParam, int lParam);

    private static Button CreateWindowButton(string glyph)
    {
        var b = new Button
        {
            Text = glyph,
            Size = new Size(46, 44),
            FlatStyle = FlatStyle.Flat,
            BackColor = Color.Transparent,
            ForeColor = Color.White,
            Font = new Font("Segoe UI", 11F),
            TabStop = false,
            Cursor = Cursors.Hand
        };
        b.FlatAppearance.BorderSize = 0;
        b.FlatAppearance.MouseOverBackColor = Color.FromArgb(30, 255, 255, 255);
        return b;
    }

    private static Panel CreateCard(string title, Label valueLabel)
    {
        var card = new Panel
        {
            Size = new Size(220, 100),
            Margin = new Padding(0, 0, 16, 0),
            BackColor = AppTheme.Surface,
            Padding = new Padding(1)
        };

        var lblTitle = new Label
        {
            Text = title,
            Font = new Font("Segoe UI", 9.5F),
            ForeColor = AppTheme.TextMuted,
            AutoSize = true,
            Location = new Point(16, 14)
        };

        valueLabel.Text = "-";
        valueLabel.Font = new Font("Segoe UI", 24F, FontStyle.Bold);
        valueLabel.ForeColor = AppTheme.Primary;
        valueLabel.AutoSize = true;
        valueLabel.Location = new Point(14, 44);

        card.Controls.Add(lblTitle);
        card.Controls.Add(valueLabel);
        return card;
    }

    private static Panel CreateGridSection(string title, DataGridView grid, int rightGap)
    {
        var section = new Panel
        {
            Dock = DockStyle.Fill,
            Padding = new Padding(0, 0, rightGap, 0)
        };

        var lblTitle = new Label
        {
            Text = title,
            Font = new Font("Segoe UI", 11F, FontStyle.Bold),
            ForeColor = AppTheme.TextDark,
            Dock = DockStyle.Top,
            Height = 28,
            TextAlign = ContentAlignment.MiddleLeft
        };

        grid.Dock = DockStyle.Fill;

        section.Controls.Add(grid);
        section.Controls.Add(lblTitle);
        return section;
    }

    private static Button CreateNavButton(string text, int width, int height, bool selected = false)
    {
        return new Button
        {
            Text = text,
            Size = new Size(width, height),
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