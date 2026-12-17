using HospitalManagementSystem.Services;
using HospitalManagementSystem.Ui;
using HospitalManagementSystem.Utilities;
using HospitalManagementSystem.Views;
using Microsoft.Extensions.DependencyInjection;

namespace HospitalManagementSystem.Forms;

/// <summary>
/// Unified single-window application shell: persistent sidebar navigation,
/// contextual module header, shortcut bar, and scoped module view host.
/// Closes with DialogResult.OK on logout so Program returns to LoginForm.
/// </summary>
public class DashboardForm : Form
{
    private readonly IServiceProvider _services;

    private readonly Dictionary<AppSection, Button> _navButtons = new();
    private readonly Panel _viewHost = new();
    private readonly Label _lblHeaderTitle = new();
    private readonly Label _lblHeaderUser = new();

    private IServiceScope? _activeScope;
    private BaseModuleView? _activeView;
    private AppSection? _activeSection;
    private bool _isLoggingOut;

    public DashboardForm(IServiceProvider services)
    {
        _services = services;
        BuildUi();
    }

    private void BuildUi()
    {
        Text = $"{AppConfig.HospitalName} - Hospital Management System";
        Size = new Size(1280, 760);
        MinimumSize = new Size(1040, 680);
        StartPosition = FormStartPosition.CenterScreen;
        BackColor = AppTheme.Background;
        Font = UiHelper.BodyFont;

        // ----- Top Header Bar (inside right main area) ------------------------
        var header = new Panel
        {
            Dock = DockStyle.Top,
            Height = 52,
            BackColor = AppTheme.Surface,
            Padding = new Padding(20, 8, 20, 8)
        };

        var headerBorder = new Panel
        {
            Dock = DockStyle.Bottom,
            Height = 1,
            BackColor = AppTheme.Border
        };

        _lblHeaderTitle.Font = UiHelper.TitleFont;
        _lblHeaderTitle.ForeColor = AppTheme.TextDark;
        _lblHeaderTitle.AutoSize = true;
        _lblHeaderTitle.Location = new Point(20, 11);

        _lblHeaderUser.Text = SessionManager.DisplayName;
        _lblHeaderUser.Font = UiHelper.SmallBoldFont;
        _lblHeaderUser.ForeColor = AppTheme.Primary;
        _lblHeaderUser.BackColor = AppTheme.PrimaryLight;
        _lblHeaderUser.Padding = new Padding(10, 5, 10, 5);
        _lblHeaderUser.AutoSize = true;
        _lblHeaderUser.Anchor = AnchorStyles.Top | AnchorStyles.Right;
        _lblHeaderUser.Location = new Point(800, 12);

        header.Controls.Add(_lblHeaderTitle);
        header.Controls.Add(_lblHeaderUser);
        header.Controls.Add(headerBorder);
        header.Resize += (_, _) => _lblHeaderUser.Left = header.ClientSize.Width - _lblHeaderUser.Width - 20;

        // ----- View Host ------------------------------------------------------
        _viewHost.Dock = DockStyle.Fill;
        _viewHost.BackColor = AppTheme.Background;

        var rightMain = new Panel { Dock = DockStyle.Fill };
        rightMain.Controls.Add(_viewHost);
        rightMain.Controls.Add(header);

        // ----- Sidebar --------------------------------------------------------
        var sidebar = new Panel
        {
            Dock = DockStyle.Left,
            Width = 230,
            BackColor = AppTheme.Sidebar
        };

        var brandPanel = new Panel
        {
            Dock = DockStyle.Top,
            Height = 112,
            Padding = new Padding(20, 18, 16, 10)
        };
        var lblLogo = new Label
        {
            Text = "HMS",
            Font = new Font("Segoe UI", 24F, FontStyle.Bold),
            ForeColor = Color.White,
            AutoSize = true,
            Location = new Point(20, 16)
        };
        var lblHospital = new Label
        {
            Text = AppConfig.HospitalName,
            Font = UiHelper.SmallFont,
            ForeColor = AppTheme.TextLight,
            Size = new Size(194, 38),
            Location = new Point(22, 60)
        };
        brandPanel.Controls.AddRange([lblLogo, lblHospital]);

        var navContainer = new Panel
        {
            Dock = DockStyle.Fill,
            AutoScroll = true,
            Padding = new Padding(12, 4, 12, 8)
        };

        var navStack = new FlowLayoutPanel
        {
            Dock = DockStyle.Top,
            AutoSize = true,
            AutoSizeMode = AutoSizeMode.GrowAndShrink,
            FlowDirection = FlowDirection.TopDown,
            WrapContents = false
        };

        var lblMenu = new Label
        {
            Text = "NAVIGATION",
            Font = UiHelper.SmallBoldFont,
            ForeColor = Color.FromArgb(145, 168, 200),
            AutoSize = true,
            Margin = new Padding(8, 0, 0, 8)
        };
        navStack.Controls.Add(lblMenu);

        AddNavItem(navStack, AppSection.Dashboard, "Dashboard");
        AddNavItem(navStack, AppSection.Patients, "Patients");
        AddNavItem(navStack, AppSection.Doctors, "Doctors");
        AddNavItem(navStack, AppSection.Departments, "Departments");
        AddNavItem(navStack, AppSection.Appointments, "Appointments");
        AddNavItem(navStack, AppSection.Admissions, "Admissions");
        AddNavItem(navStack, AppSection.Billing, "Billing & Payments");
        AddNavItem(navStack, AppSection.Reports, "Reports");

        if (Permissions.CanManageUsers)
        {
            AddNavItem(navStack, AppSection.Users, "Users");
        }

        navContainer.Controls.Add(navStack);

        // Bottom account controls
        var bottomPanel = new Panel
        {
            Dock = DockStyle.Bottom,
            Height = 148,
            Padding = new Padding(12, 8, 12, 12),
            BackColor = Color.FromArgb(18, 41, 77)
        };

        var lblUser = new Label
        {
            Text = $"Signed in as\r\n{SessionManager.DisplayName}",
            Font = UiHelper.SmallFont,
            ForeColor = AppTheme.TextLight,
            Dock = DockStyle.Top,
            Height = 38,
            Padding = new Padding(8, 0, 0, 0)
        };

        var btnChangePassword = CreateSidebarActionButton("Change Password");
        btnChangePassword.Dock = DockStyle.Bottom;
        btnChangePassword.Click += (_, _) => OpenChangePassword();

        var btnLogout = CreateSidebarActionButton("Logout");
        btnLogout.Dock = DockStyle.Bottom;
        btnLogout.ForeColor = Color.FromArgb(255, 195, 195);
        btnLogout.Click += BtnLogout_Click;

        bottomPanel.Controls.Add(btnChangePassword);
        bottomPanel.Controls.Add(btnLogout);
        bottomPanel.Controls.Add(lblUser);

        sidebar.Controls.Add(navContainer);
        sidebar.Controls.Add(brandPanel);
        sidebar.Controls.Add(bottomPanel);

        Controls.Add(rightMain);
        Controls.Add(sidebar);
    }

    protected override async void OnShown(EventArgs e)
    {
        base.OnShown(e);
        await NavigateAsync(AppSection.Dashboard);
    }

    protected override void OnFormClosing(FormClosingEventArgs e)
    {
        if (!_isLoggingOut && _activeView is { HasUnsavedChanges: true })
        {
            var confirm = MessageBox.Show(
                this,
                "You have unsaved changes in the current view. Exit anyway?",
                "Unsaved Changes",
                MessageBoxButtons.YesNo,
                MessageBoxIcon.Warning);

            if (confirm != DialogResult.Yes)
            {
                e.Cancel = true;
                return;
            }
        }

        DisposeActiveView();
        base.OnFormClosing(e);
    }

    protected override bool ProcessCmdKey(ref Message msg, Keys keyData)
    {
        if (_activeView is not null && keyData is (Keys.Control | Keys.S)
            or (Keys.Control | Keys.N)
            or (Keys.Control | Keys.F)
            or Keys.F5
            or Keys.Escape)
        {
            _activeView.HandleShortcut(keyData);
            return true;
        }

        return base.ProcessCmdKey(ref msg, keyData);
    }

    private async Task NavigateAsync(AppSection section, NavigationRequest? request = null)
    {
        if (_activeSection == section && request is null)
        {
            if (_activeView is not null)
            {
                await _activeView.OnActivatedAsync();
            }
            return;
        }

        if (_activeView is { HasUnsavedChanges: true })
        {
            var confirm = MessageBox.Show(
                this,
                "You have unsaved changes on this screen. Leave without saving?",
                "Unsaved Changes",
                MessageBoxButtons.YesNo,
                MessageBoxIcon.Warning);

            if (confirm != DialogResult.Yes)
            {
                return;
            }
        }

        DisposeActiveView();

        var scope = _services.CreateScope();
        BaseModuleView view = section switch
        {
            AppSection.Dashboard => new DashboardView(scope.ServiceProvider.GetRequiredService<IDashboardService>()),
            AppSection.Patients => new PatientsView(scope.ServiceProvider.GetRequiredService<IPatientService>()),
            AppSection.Doctors => new DoctorsView(scope.ServiceProvider.GetRequiredService<IDoctorService>()),
            AppSection.Departments => new DepartmentsView(scope.ServiceProvider.GetRequiredService<IDepartmentService>()),
            AppSection.Appointments => new AppointmentsView(scope.ServiceProvider.GetRequiredService<IAppointmentService>()),
            AppSection.Admissions => new AdmissionsView(scope.ServiceProvider.GetRequiredService<IAdmissionService>()),
            AppSection.Billing => new BillingView(scope.ServiceProvider.GetRequiredService<IBillService>()),
            AppSection.Reports => new ReportsView(scope.ServiceProvider.GetRequiredService<IReportService>()),
            AppSection.Users => new UsersView(scope.ServiceProvider.GetRequiredService<IUserService>()),
            _ => throw new ArgumentOutOfRangeException(nameof(section), section, null)
        };

        view.NavigationRequested += async req => await NavigateAsync(req.Section, req);

        _activeScope = scope;
        _activeView = view;
        _activeSection = section;

        _lblHeaderTitle.Text = view.Title;
        UpdateSidebarHighlight(section);

        _viewHost.SuspendLayout();
        _viewHost.Controls.Clear();
        _viewHost.Controls.Add(view);
        _viewHost.ResumeLayout();

        await view.OnActivatedAsync(request);
    }

    private void DisposeActiveView()
    {
        _viewHost.Controls.Clear();
        _activeView?.Dispose();
        _activeView = null;
        _activeScope?.Dispose();
        _activeScope = null;
        _activeSection = null;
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
        if (_activeView is { HasUnsavedChanges: true })
        {
            var discard = MessageBox.Show(
                this,
                "You have unsaved changes. Log out and discard them?",
                "Unsaved Changes",
                MessageBoxButtons.YesNo,
                MessageBoxIcon.Warning);
            if (discard != DialogResult.Yes) return;
        }

        var answer = MessageBox.Show(
            this,
            "Are you sure you want to log out?",
            "Confirm Logout",
            MessageBoxButtons.YesNo,
            MessageBoxIcon.Question);

        if (answer != DialogResult.Yes) return;

        _isLoggingOut = true;
        SessionManager.Clear();
        DialogResult = DialogResult.OK;
        Close();
    }

    private void AddNavItem(FlowLayoutPanel stack, AppSection section, string text)
    {
        var btn = new Button
        {
            Text = "  " + text,
            Size = new Size(204, 40),
            FlatStyle = FlatStyle.Flat,
            ForeColor = Color.White,
            BackColor = AppTheme.Sidebar,
            Font = UiHelper.BodyFont,
            TextAlign = ContentAlignment.MiddleLeft,
            Padding = new Padding(10, 0, 0, 0),
            Margin = new Padding(0, 0, 0, 4),
            Cursor = Cursors.Hand,
            TabStop = false
        };
        btn.FlatAppearance.BorderSize = 0;
        btn.FlatAppearance.MouseOverBackColor = AppTheme.SidebarHover;
        btn.Click += async (_, _) => await NavigateAsync(section);

        _navButtons[section] = btn;
        stack.Controls.Add(btn);
    }

    private static Button CreateSidebarActionButton(string text)
    {
        var btn = new Button
        {
            Text = "  " + text,
            Height = 38,
            FlatStyle = FlatStyle.Flat,
            ForeColor = Color.White,
            BackColor = Color.FromArgb(18, 41, 77),
            Font = UiHelper.BodyFont,
            TextAlign = ContentAlignment.MiddleLeft,
            Padding = new Padding(10, 0, 0, 0),
            Cursor = Cursors.Hand,
            TabStop = false
        };
        btn.FlatAppearance.BorderSize = 0;
        btn.FlatAppearance.MouseOverBackColor = AppTheme.SidebarHover;
        return btn;
    }

    private void UpdateSidebarHighlight(AppSection active)
    {
        foreach (var (section, btn) in _navButtons)
        {
            var isSelected = section == active;
            btn.BackColor = isSelected ? AppTheme.SidebarActive : AppTheme.Sidebar;
            btn.Font = isSelected ? UiHelper.BodyBoldFont : UiHelper.BodyFont;
        }
    }
}
