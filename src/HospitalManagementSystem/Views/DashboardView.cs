using HospitalManagementSystem.Services;
using HospitalManagementSystem.Ui;
using HospitalManagementSystem.Utilities;

namespace HospitalManagementSystem.Views;

public class DashboardView : BaseModuleView
{
    private readonly IDashboardService _service;

    private readonly Label _lblPatientsValue = new();
    private readonly Label _lblDoctorsValue = new();
    private readonly Label _lblTodayApptsValue = new();
    private readonly Label _lblTodayApptsSub = new();
    private readonly Label _lblAdmissionsValue = new();
    private readonly Label _lblOutstandingValue = new();
    private readonly Label _lblOutstandingSub = new();
    private readonly Label _lblCollectedTodayValue = new();

    private readonly DataGridView _gridAppointments = new();
    private readonly DataGridView _gridPayments = new();
    private readonly Button _btnRefresh = UiHelper.CreateSecondaryButton("Refresh", 96, 32);
    private readonly Label _lblStatus = new();

    private IReadOnlyList<RecentAppointmentDto> _appointments = Array.Empty<RecentAppointmentDto>();
    private IReadOnlyList<RecentPaymentDto> _payments = Array.Empty<RecentPaymentDto>();

    public override string Title => "Dashboard";

    public DashboardView(IDashboardService service)
    {
        _service = service;
        BuildUi();
    }

    private void BuildUi()
    {
        Padding = new Padding(20, 14, 20, 14);

        // ----- Quick actions strip --------------------------------------------
        var actionsBar = new FlowLayoutPanel
        {
            Dock = DockStyle.Top,
            Height = 44,
            FlowDirection = FlowDirection.LeftToRight,
            WrapContents = false,
            Padding = new Padding(0, 4, 0, 4)
        };

        var btnNewPatient = UiHelper.CreateAccentButton("+ Register Patient", 148, 32);
        btnNewPatient.Click += (_, _) => NavigateTo(AppSection.Patients, openCreateModal: true);

        var btnNewAppt = UiHelper.CreatePrimaryButton("+ Book Appointment", 156, 32);
        btnNewAppt.Click += (_, _) => NavigateTo(AppSection.Appointments, openCreateModal: true);

        var btnAdmit = UiHelper.CreateSecondaryButton("+ Admit Patient", 136, 32);
        btnAdmit.Click += (_, _) => NavigateTo(AppSection.Admissions, openCreateModal: true);

        var btnBill = UiHelper.CreateSecondaryButton("+ Create Bill", 124, 32);
        btnBill.Click += (_, _) => NavigateTo(AppSection.Billing, openCreateModal: true);

        _btnRefresh.Click += async (_, _) => await LoadAsync();

        actionsBar.Controls.AddRange([btnNewPatient, btnNewAppt, btnAdmit, btnBill, _btnRefresh]);

        // ----- 6 Responsive KPI Cards (2 rows x 3 cols) -----------------------
        var kpiGrid = new TableLayoutPanel
        {
            Dock = DockStyle.Top,
            Height = 208,
            ColumnCount = 3,
            RowCount = 2,
            Margin = new Padding(0, 8, 0, 8)
        };
        kpiGrid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 33.33F));
        kpiGrid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 33.33F));
        kpiGrid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 33.34F));
        kpiGrid.RowStyles.Add(new RowStyle(SizeType.Percent, 50F));
        kpiGrid.RowStyles.Add(new RowStyle(SizeType.Percent, 50F));

        kpiGrid.Controls.Add(
            CreateKpiCard("Total Patients", _lblPatientsValue, null, AppTheme.Primary,
                null, () => NavigateTo(AppSection.Patients)), 0, 0);
        kpiGrid.Controls.Add(
            CreateKpiCard("Active Doctors", _lblDoctorsValue, null, AppTheme.Accent,
                null, () => NavigateTo(AppSection.Doctors)), 1, 0);
        kpiGrid.Controls.Add(
            CreateKpiCard("Today's Appointments", _lblTodayApptsValue, _lblTodayApptsSub, AppTheme.Info,
                null, () => NavigateTo(AppSection.Appointments)), 2, 0);
        kpiGrid.Controls.Add(
            CreateKpiCard("Current Admissions", _lblAdmissionsValue, null, AppTheme.Warning,
                null, () => NavigateTo(AppSection.Admissions)), 0, 1);
        kpiGrid.Controls.Add(
            CreateKpiCard("Outstanding Balance", _lblOutstandingValue, _lblOutstandingSub, AppTheme.Danger,
                null, () => NavigateTo(AppSection.Billing)), 1, 1);
        kpiGrid.Controls.Add(
            CreateKpiCard("Collected Today", _lblCollectedTodayValue, null, AppTheme.Success,
                null, () => NavigateTo(AppSection.Reports)), 2, 1);

        // ----- Activity Grids -------------------------------------------------
        var split = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 2,
            RowCount = 1,
            Padding = new Padding(0, 8, 0, 0)
        };
        split.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 52F));
        split.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 48F));
        split.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));

        UiHelper.ConfigureGrid(_gridAppointments);
        UiHelper.AttachStatusFormatting(_gridAppointments, nameof(RecentAppointmentDto.Status));
        UiHelper.AttachColumnSorting(_gridAppointments, () => _appointments, BindAppointments);

        UiHelper.ConfigureGrid(_gridPayments);
        UiHelper.AttachColumnSorting(_gridPayments, () => _payments, BindPayments);

        split.Controls.Add(CreateGridCard("Today & Recent Appointments", _gridAppointments,
            "View All →", () => NavigateTo(AppSection.Appointments)), 0, 0);
        split.Controls.Add(CreateGridCard("Recent Payments", _gridPayments,
            "Open Billing →", () => NavigateTo(AppSection.Billing)), 1, 0);

        // ----- Status Strip ---------------------------------------------------
        _lblStatus.Dock = DockStyle.Bottom;
        _lblStatus.Height = 24;
        _lblStatus.Font = UiHelper.SmallFont;
        _lblStatus.ForeColor = AppTheme.TextMuted;
        _lblStatus.TextAlign = ContentAlignment.MiddleLeft;
        _lblStatus.Text = "Loading dashboard...";

        Controls.Add(split);
        Controls.Add(kpiGrid);
        Controls.Add(actionsBar);
        Controls.Add(_lblStatus);
    }

    public override async Task OnActivatedAsync(NavigationRequest? request = null)
        => await LoadAsync();

    public override void HandleShortcut(Keys keyData)
    {
        if (keyData == Keys.F5)
        {
            _ = LoadAsync();
        }
    }

    private async Task LoadAsync()
    {
        await RunBusyAsync(async () =>
        {
            try
            {
                var stats = await _service.GetExtendedStatsAsync();
                _lblPatientsValue.Text = stats.TotalPatients.ToString("N0");
                _lblDoctorsValue.Text = stats.TotalDoctors.ToString("N0");
                _lblTodayApptsValue.Text = stats.TodayAppointments.ToString("N0");
                _lblTodayApptsSub.Text = $"{stats.TodayScheduledAppointments} scheduled today · {stats.TotalAppointments:N0} total";
                _lblAdmissionsValue.Text = stats.CurrentAdmissions.ToString("N0");
                _lblOutstandingValue.Text = stats.TotalOutstandingBalance.ToString("N2");
                _lblOutstandingSub.Text = $"{stats.OpenBillsCount} open bill(s)";
                _lblCollectedTodayValue.Text = stats.CollectedToday.ToString("N2");

                var todayAppts = await _service.GetTodayAppointmentsAsync(10);
                _appointments = todayAppts.Count > 0
                    ? todayAppts
                    : await _service.GetRecentAppointmentsAsync(10);
                BindAppointments(_appointments);

                _payments = await _service.GetRecentPaymentsAsync(10);
                BindPayments(_payments);

                _lblStatus.Text = $"Last refreshed at {DateTime.Now:HH:mm:ss}";
            }
            catch (Exception ex)
            {
                _lblStatus.Text = "Dashboard data could not be loaded.";
                ShowUnexpected(ex);
            }
        }, _btnRefresh);
    }

    private void BindAppointments(IReadOnlyList<RecentAppointmentDto> rows)
    {
        _appointments = rows;
        _gridAppointments.DataSource = rows.ToList();
        UiHelper.SetColumn(_gridAppointments, nameof(RecentAppointmentDto.AppointmentDateTime), "Date / Time", "yyyy-MM-dd HH:mm", 115, 115);
        UiHelper.SetColumn(_gridAppointments, nameof(RecentAppointmentDto.PatientName), "Patient", fillWeight: 120);
        UiHelper.SetColumn(_gridAppointments, nameof(RecentAppointmentDto.DoctorName), "Doctor", fillWeight: 120);
        UiHelper.SetColumn(_gridAppointments, nameof(RecentAppointmentDto.Status), "Status", fillWeight: 85, minWidth: 80);
    }

    private void BindPayments(IReadOnlyList<RecentPaymentDto> rows)
    {
        _payments = rows;
        _gridPayments.DataSource = rows.ToList();
        UiHelper.SetColumn(_gridPayments, nameof(RecentPaymentDto.PaymentDate), "Date", "yyyy-MM-dd", 85, 80);
        UiHelper.SetColumn(_gridPayments, nameof(RecentPaymentDto.PatientName), "Patient", fillWeight: 110);
        UiHelper.SetColumn(_gridPayments, nameof(RecentPaymentDto.ServiceDescription), "Service", fillWeight: 130);
        UiHelper.SetColumn(_gridPayments, nameof(RecentPaymentDto.AmountPaid), "Amount", "N2", 80, 75, DataGridViewContentAlignment.MiddleRight);
        UiHelper.SetColumn(_gridPayments, nameof(RecentPaymentDto.PaymentMethod), "Method", fillWeight: 85);
    }

    private static Panel CreateKpiCard(
        string title,
        Label valueLabel,
        Label? dynamicSubLabel,
        Color accentColor,
        string? staticSubtitle,
        Action onClick)
    {
        var card = new Panel
        {
            Dock = DockStyle.Fill,
            Margin = new Padding(0, 0, 12, 10),
            BackColor = AppTheme.Surface,
            Cursor = Cursors.Hand
        };

        var topBar = new Panel
        {
            Dock = DockStyle.Top,
            Height = 4,
            BackColor = accentColor
        };

        var body = new Panel
        {
            Dock = DockStyle.Fill,
            Padding = new Padding(14, 10, 14, 10)
        };

        var lblTitle = new Label
        {
            Text = title,
            Font = UiHelper.KpiTitleFont,
            ForeColor = AppTheme.TextMuted,
            AutoSize = true,
            Location = new Point(14, 10),
            Cursor = Cursors.Hand
        };

        valueLabel.Text = "-";
        valueLabel.Font = UiHelper.KpiValueFont;
        valueLabel.ForeColor = AppTheme.TextDark;
        valueLabel.AutoSize = true;
        valueLabel.Location = new Point(12, 32);
        valueLabel.Cursor = Cursors.Hand;

        var subLabel = dynamicSubLabel ?? new Label();
        subLabel.Text = staticSubtitle ?? string.Empty;
        subLabel.Font = UiHelper.SmallFont;
        subLabel.ForeColor = AppTheme.TextMuted;
        subLabel.AutoSize = true;
        subLabel.Location = new Point(14, 72);
        subLabel.Cursor = Cursors.Hand;

        body.Controls.AddRange([lblTitle, valueLabel, subLabel]);
        card.Controls.Add(body);
        card.Controls.Add(topBar);

        void AttachHoverAndClick(Control ctrl)
        {
            ctrl.Click += (_, _) => onClick();
            ctrl.MouseEnter += (_, _) => card.BackColor = AppTheme.SurfaceAlt;
            ctrl.MouseLeave += (_, _) => card.BackColor = AppTheme.Surface;
        }

        AttachHoverAndClick(card);
        AttachHoverAndClick(body);
        AttachHoverAndClick(lblTitle);
        AttachHoverAndClick(valueLabel);
        AttachHoverAndClick(subLabel);

        return card;
    }

    private static Panel CreateGridCard(string title, DataGridView grid, string linkText, Action onLink)
    {
        var card = new Panel
        {
            Dock = DockStyle.Fill,
            BackColor = AppTheme.Surface,
            Margin = new Padding(0, 0, 12, 4),
            Padding = new Padding(12)
        };

        var header = new Panel { Dock = DockStyle.Top, Height = 32 };
        var lbl = new Label
        {
            Text = title,
            Font = UiHelper.SectionFont,
            ForeColor = AppTheme.TextDark,
            Dock = DockStyle.Left,
            AutoSize = true
        };

        var lnk = new LinkLabel
        {
            Text = linkText,
            Font = UiHelper.SmallBoldFont,
            LinkColor = AppTheme.Primary,
            ActiveLinkColor = AppTheme.Accent,
            Dock = DockStyle.Right,
            AutoSize = true,
            Padding = new Padding(0, 4, 0, 0),
            LinkBehavior = LinkBehavior.HoverUnderline
        };
        lnk.LinkClicked += (_, _) => onLink();

        header.Controls.Add(lbl);
        header.Controls.Add(lnk);

        card.Controls.Add(grid);
        card.Controls.Add(header);
        return card;
    }
}
