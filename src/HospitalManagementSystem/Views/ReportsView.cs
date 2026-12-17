using System.Drawing.Drawing2D;
using HospitalManagementSystem.Services;
using HospitalManagementSystem.Ui;
using HospitalManagementSystem.Utilities;

namespace HospitalManagementSystem.Views;

public class ReportsView : BaseModuleView
{
    private const int ReportAppointmentsByStatus = 0;
    private const int ReportDoctorWorkload = 1;
    private const int ReportDepartmentSummary = 2;
    private const int ReportBillingRevenue = 3;
    private const int ReportAdmissionsOccupancy = 4;
    private const int ReportOutstandingBalances = 5;

    private readonly IReportService _service;

    private readonly ComboBox _cboReport = new();
    private readonly DateTimePicker _dtpFrom = new();
    private readonly DateTimePicker _dtpTo = new();
    private readonly Button _btnGenerate = UiHelper.CreatePrimaryButton("Generate", 98, 30);
    private readonly Button _btnExport = UiHelper.CreateSecondaryButton("Export CSV", 104, 30);
    private readonly Label _lblStatus = new();

    private readonly Label _lblPatientsValue = new();
    private readonly Label _lblDoctorsValue = new();
    private readonly Label _lblAppointmentsValue = new();
    private readonly Label _lblBilledValue = new();
    private readonly Label _lblCollectedValue = new();
    private readonly Label _lblOutstandingValue = new();

    private readonly DataGridView _grid = new();
    private readonly Panel _chartPanel = new();
    private string _chartTitle = string.Empty;
    private List<(string Label, double Value, Color BarColor)> _chartBars = new();

    public override string Title => "Reports";

    public ReportsView(IReportService service)
    {
        _service = service;
        BuildUi();
    }

    private void BuildUi()
    {
        Padding = new Padding(14, 10, 14, 10);

        // ----- Filter Strip ---------------------------------------------------
        var filterStrip = new Panel { Dock = DockStyle.Top, Height = 82, BackColor = AppTheme.SurfaceAlt, Padding = new Padding(12, 8, 12, 8) };

        var row1 = new FlowLayoutPanel { Dock = DockStyle.Top, Height = 36, FlowDirection = FlowDirection.LeftToRight, WrapContents = false };

        _cboReport.Size = new Size(240, 29);
        _cboReport.DropDownStyle = ComboBoxStyle.DropDownList;
        _cboReport.Items.AddRange([
            "Appointments by Status",
            "Doctor Workload",
            "Department Summary",
            "Billing & Revenue",
            "Admissions & Ward Occupancy",
            "Outstanding Balances (Open Bills)"
        ]);
        _cboReport.SelectedIndex = 0;
        _cboReport.Margin = new Padding(0, 2, 12, 0);
        _cboReport.SelectedIndexChanged += async (_, _) => await GenerateAsync();

        var lblFrom = new Label { Text = "From", AutoSize = true, Margin = new Padding(0, 6, 4, 0), ForeColor = AppTheme.TextMuted };
        _dtpFrom.Size = new Size(112, 28);
        _dtpFrom.Format = DateTimePickerFormat.Custom;
        _dtpFrom.CustomFormat = "yyyy-MM-dd";
        _dtpFrom.MinDate = new DateTime(1900, 1, 1);
        _dtpFrom.MaxDate = new DateTime(2100, 12, 31);
        _dtpFrom.Value = DateTime.Today.AddMonths(-1);
        _dtpFrom.Margin = new Padding(0, 2, 10, 0);

        var lblTo = new Label { Text = "To", AutoSize = true, Margin = new Padding(0, 6, 4, 0), ForeColor = AppTheme.TextMuted };
        _dtpTo.Size = new Size(112, 28);
        _dtpTo.Format = DateTimePickerFormat.Custom;
        _dtpTo.CustomFormat = "yyyy-MM-dd";
        _dtpTo.MinDate = new DateTime(1900, 1, 1);
        _dtpTo.MaxDate = new DateTime(2100, 12, 31);
        _dtpTo.Value = DateTime.Today.AddDays(7);
        _dtpTo.Margin = new Padding(0, 2, 12, 0);

        _btnGenerate.Click += async (_, _) => await GenerateAsync();
        _btnExport.Click += (_, _) => UiHelper.ExportGridToCsv(FindForm()!, _grid, "hms_report");

        row1.Controls.AddRange([_cboReport, lblFrom, _dtpFrom, lblTo, _dtpTo, _btnGenerate, _btnExport]);

        var row2 = new FlowLayoutPanel { Dock = DockStyle.Bottom, Height = 30, FlowDirection = FlowDirection.LeftToRight, WrapContents = false };
        row2.Controls.Add(CreatePresetButton("Today", () => SetRange(DateTime.Today, DateTime.Today)));
        row2.Controls.Add(CreatePresetButton("Last 7 Days", () => SetRange(DateTime.Today.AddDays(-6), DateTime.Today)));
        row2.Controls.Add(CreatePresetButton("This Month", () => SetRange(new DateTime(DateTime.Today.Year, DateTime.Today.Month, 1), DateTime.Today)));
        row2.Controls.Add(CreatePresetButton("Last 30 Days", () => SetRange(DateTime.Today.AddDays(-29), DateTime.Today)));
        row2.Controls.Add(CreatePresetButton("All Time", () => SetRange(new DateTime(2000, 1, 1), DateTime.Today.AddYears(1))));

        filterStrip.Controls.Add(row1);
        filterStrip.Controls.Add(row2);

        // ----- 6 KPI Cards ----------------------------------------------------
        var cards = new TableLayoutPanel
        {
            Dock = DockStyle.Top,
            Height = 84,
            ColumnCount = 6,
            RowCount = 1,
            Padding = new Padding(0, 8, 0, 6)
        };
        for (var i = 0; i < 6; i++) cards.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F / 6F));
        cards.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));

        cards.Controls.Add(CreateCard("Total Patients", _lblPatientsValue, AppTheme.Primary), 0, 0);
        cards.Controls.Add(CreateCard("Total Doctors", _lblDoctorsValue, AppTheme.Accent), 1, 0);
        cards.Controls.Add(CreateCard("Appointments (period)", _lblAppointmentsValue, AppTheme.Info), 2, 0);
        cards.Controls.Add(CreateCard("Billed (period)", _lblBilledValue, AppTheme.PrimaryDark), 3, 0);
        cards.Controls.Add(CreateCard("Collected (period)", _lblCollectedValue, AppTheme.Success), 4, 0);
        cards.Controls.Add(CreateCard("Outstanding Total", _lblOutstandingValue, AppTheme.Danger), 5, 0);

        // ----- Split: Data Grid (left) + Visual Bar Chart (right) -------------
        var contentSplit = UiHelper.CreateSplitContainer(
            splitterDistance: 640,
            panel1MinSize: 360,
            panel2MinSize: 240,
            fixedPanel: FixedPanel.None,
            padding: new Padding(0, 4, 0, 4));

        UiHelper.ConfigureGrid(_grid);
        UiHelper.AttachStatusFormatting(_grid, nameof(StatusCountRow.Status), nameof(OutstandingBillRow.Status));
        contentSplit.Panel1.Controls.Add(_grid);

        _chartPanel.Dock = DockStyle.Fill;
        _chartPanel.BackColor = AppTheme.Surface;
        _chartPanel.Paint += ChartPanel_Paint;
        _chartPanel.Resize += (_, _) => _chartPanel.Invalidate();
        contentSplit.Panel2.Controls.Add(_chartPanel);

        // ----- Status Strip ---------------------------------------------------
        _lblStatus.Dock = DockStyle.Bottom;
        _lblStatus.Height = 26;
        _lblStatus.BackColor = AppTheme.SurfaceAlt;
        _lblStatus.ForeColor = AppTheme.TextMuted;
        _lblStatus.Font = UiHelper.SmallFont;
        _lblStatus.TextAlign = ContentAlignment.MiddleLeft;
        _lblStatus.Padding = new Padding(8, 0, 0, 0);
        _lblStatus.Text = string.Empty;

        Controls.Add(contentSplit);
        Controls.Add(cards);
        Controls.Add(filterStrip);
        Controls.Add(_lblStatus);
    }

    public override async Task OnActivatedAsync(NavigationRequest? request = null)
        => await GenerateAsync();

    public override void HandleShortcut(Keys keyData)
    {
        if (keyData == Keys.F5) _ = GenerateAsync();
    }

    private async Task SetRange(DateTime from, DateTime to)
    {
        _dtpFrom.Value = from;
        _dtpTo.Value = to;
        await GenerateAsync();
    }

    private async Task GenerateAsync()
    {
        var from = _dtpFrom.Value.Date;
        var to = _dtpTo.Value.Date;

        if (to < from)
        {
            MessageBox.Show(FindForm(), "The 'To' date cannot be before the 'From' date.",
                "Invalid Range", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return;
        }

        await RunBusyAsync(async () =>
        {
            try
            {
                var summary = await _service.GetSummaryAsync(from, to);
                _lblPatientsValue.Text = summary.TotalPatients.ToString("N0");
                _lblDoctorsValue.Text = summary.TotalDoctors.ToString("N0");
                _lblAppointmentsValue.Text = summary.AppointmentsInPeriod.ToString("N0");
                _lblBilledValue.Text = summary.BilledInPeriod.ToString("N2");
                _lblCollectedValue.Text = summary.CollectedInPeriod.ToString("N2");
                _lblOutstandingValue.Text = summary.OutstandingTotal.ToString("N2");

                switch (_cboReport.SelectedIndex)
                {
                    case ReportAppointmentsByStatus:
                    {
                        var rows = await _service.GetAppointmentStatusReportAsync(from, to);
                        _grid.DataSource = rows.ToList();
                        ApplyStatusHeaders();
                        UpdateChart("Appointments by Status", rows.Select(r => (r.Status, (double)r.Count, StatusColor(r.Status))));
                        break;
                    }
                    case ReportDoctorWorkload:
                    {
                        var rows = await _service.GetDoctorWorkloadReportAsync(from, to);
                        _grid.DataSource = rows.ToList();
                        ApplyWorkloadHeaders();
                        UpdateChart("Appointments per Doctor", rows.Take(8).Select(r => (r.DoctorName, (double)r.Total, AppTheme.Primary)));
                        break;
                    }
                    case ReportDepartmentSummary:
                    {
                        var rows = await _service.GetDepartmentReportAsync(from, to);
                        _grid.DataSource = rows.ToList();
                        ApplyDepartmentHeaders();
                        UpdateChart("Appointments by Department", rows.Take(8).Select(r => (r.DepartmentName, (double)r.Appointments, AppTheme.Accent)));
                        break;
                    }
                    case ReportBillingRevenue:
                    {
                        var rows = await _service.GetRevenueReportAsync(from, to);
                        _grid.DataSource = rows.ToList();
                        ApplyRevenueHeaders();
                        UpdateChart("Collected Revenue by Method", rows.Select(r => (r.PaymentMethod, (double)r.TotalPaid, AppTheme.Success)));
                        break;
                    }
                    case ReportAdmissionsOccupancy:
                    {
                        var rows = await _service.GetAdmissionReportAsync(from, to);
                        _grid.DataSource = rows.ToList();
                        ApplyAdmissionHeaders();
                        UpdateChart("Admissions in Period by Ward", rows.Take(8).Select(r => (r.Ward, (double)r.AdmissionsInPeriod, AppTheme.Warning)));
                        break;
                    }
                    default:
                    {
                        var rows = await _service.GetOutstandingBillsReportAsync();
                        _grid.DataSource = rows.ToList();
                        ApplyOutstandingHeaders();
                        UpdateChart("Top Outstanding Balances", rows.Take(8).Select(r => ($"#{r.BillId} {r.PatientName}", (double)r.OutstandingBalance, AppTheme.Danger)));
                        break;
                    }
                }

                _lblStatus.Text =
                    $"Report: {_cboReport.SelectedItem}  ·  Period {from:yyyy-MM-dd} to {to:yyyy-MM-dd}  ·  Generated {DateTime.Now:HH:mm:ss}";
            }
            catch (Exception ex)
            {
                _lblStatus.Text = "Report could not be generated.";
                ShowUnexpected(ex);
            }
        }, _btnGenerate, _btnExport);
    }

    private void UpdateChart(string title, IEnumerable<(string Label, double Value, Color Color)> bars)
    {
        _chartTitle = title;
        _chartBars = bars.ToList();
        _chartPanel.Invalidate();
    }

    private void ChartPanel_Paint(object? sender, PaintEventArgs e)
    {
        var g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.Clear(AppTheme.Surface);

        using var titleBrush = new SolidBrush(AppTheme.TextDark);
        using var mutedBrush = new SolidBrush(AppTheme.TextMuted);
        using var trackBrush = new SolidBrush(AppTheme.SurfaceAlt);

        g.DrawString(_chartTitle, UiHelper.SectionFont, titleBrush, 16, 14);

        if (_chartBars.Count == 0 || _chartBars.All(b => b.Value <= 0))
        {
            g.DrawString("No chart data for the selected range.", UiHelper.BodyFont, mutedBrush, 16, 52);
            return;
        }

        var maxVal = Math.Max(1.0, _chartBars.Max(b => b.Value));
        var startY = 52;
        var rowHeight = Math.Min(46, Math.Max(30, (_chartPanel.ClientSize.Height - startY - 20) / _chartBars.Count));
        var barWidth = Math.Max(80, _chartPanel.ClientSize.Width - 36);

        for (var i = 0; i < _chartBars.Count; i++)
        {
            var item = _chartBars[i];
            var y = startY + i * rowHeight;

            var valueText = item.Value % 1 == 0 ? item.Value.ToString("N0") : item.Value.ToString("N2");
            g.DrawString(item.Label, UiHelper.SmallBoldFont, titleBrush, 16, y);

            var valSize = g.MeasureString(valueText, UiHelper.SmallBoldFont);
            g.DrawString(valueText, UiHelper.SmallBoldFont, mutedBrush, _chartPanel.ClientSize.Width - valSize.Width - 16, y);

            var barRect = new Rectangle(16, y + 18, barWidth, 12);
            g.FillRectangle(trackBrush, barRect);

            var fillW = (int)Math.Round(barWidth * (item.Value / maxVal));
            if (fillW > 0)
            {
                using var barBrush = new SolidBrush(item.BarColor);
                g.FillRectangle(barBrush, new Rectangle(16, y + 18, Math.Max(4, fillW), 12));
            }
        }
    }

    private static Color StatusColor(string status) => status switch
    {
        "Scheduled" => AppTheme.Info,
        "Completed" => AppTheme.Success,
        "Cancelled" => AppTheme.Danger,
        _ => AppTheme.Primary
    };

    private Button CreatePresetButton(string text, Func<Task> onClick)
    {
        var btn = new Button
        {
            Text = text,
            AutoSize = true,
            Height = 24,
            FlatStyle = FlatStyle.Flat,
            BackColor = AppTheme.Surface,
            ForeColor = AppTheme.TextDark,
            Font = UiHelper.SmallFont,
            Cursor = Cursors.Hand,
            Margin = new Padding(0, 2, 6, 0),
            Padding = new Padding(6, 0, 6, 0)
        };
        btn.FlatAppearance.BorderColor = AppTheme.Border;
        btn.Click += async (_, _) => await onClick();
        return btn;
    }

    private static Panel CreateCard(string title, Label valueLabel, Color accent)
    {
        var card = new Panel
        {
            Dock = DockStyle.Fill,
            Margin = new Padding(0, 0, 8, 0),
            BackColor = AppTheme.Surface
        };

        var bar = new Panel { Dock = DockStyle.Top, Height = 3, BackColor = accent };
        var lblTitle = new Label
        {
            Text = title,
            Font = UiHelper.SmallFont,
            ForeColor = AppTheme.TextMuted,
            AutoSize = true,
            Location = new Point(10, 10)
        };

        valueLabel.Text = "-";
        valueLabel.Font = new Font("Segoe UI", 16F, FontStyle.Bold);
        valueLabel.ForeColor = AppTheme.TextDark;
        valueLabel.AutoSize = true;
        valueLabel.Location = new Point(10, 32);

        card.Controls.AddRange([lblTitle, valueLabel, bar]);
        return card;
    }

    private void ApplyStatusHeaders()
    {
        UiHelper.SetColumn(_grid, nameof(StatusCountRow.Status), "Status", fillWeight: 120, sortable: false);
        UiHelper.SetColumn(_grid, nameof(StatusCountRow.Count), "Appointments", "N0", 100, 80, DataGridViewContentAlignment.MiddleRight, sortable: false);
    }

    private void ApplyWorkloadHeaders()
    {
        UiHelper.SetColumn(_grid, nameof(DoctorWorkloadRow.DoctorName), "Doctor", fillWeight: 135, sortable: false);
        UiHelper.SetColumn(_grid, nameof(DoctorWorkloadRow.DepartmentName), "Department", fillWeight: 115, sortable: false);
        UiHelper.SetColumn(_grid, nameof(DoctorWorkloadRow.Total), "Total", "N0", 60, 55, DataGridViewContentAlignment.MiddleRight, sortable: false);
        UiHelper.SetColumn(_grid, nameof(DoctorWorkloadRow.Scheduled), "Scheduled", "N0", 72, 65, DataGridViewContentAlignment.MiddleRight, sortable: false);
        UiHelper.SetColumn(_grid, nameof(DoctorWorkloadRow.Completed), "Completed", "N0", 72, 65, DataGridViewContentAlignment.MiddleRight, sortable: false);
        UiHelper.SetColumn(_grid, nameof(DoctorWorkloadRow.Cancelled), "Cancelled", "N0", 72, 65, DataGridViewContentAlignment.MiddleRight, sortable: false);
    }

    private void ApplyDepartmentHeaders()
    {
        UiHelper.SetColumn(_grid, nameof(DepartmentSummaryRow.DepartmentName), "Department", fillWeight: 130, sortable: false);
        UiHelper.SetColumn(_grid, nameof(DepartmentSummaryRow.Location), "Location", fillWeight: 130, sortable: false);
        UiHelper.SetColumn(_grid, nameof(DepartmentSummaryRow.Doctors), "Doctors", "N0", 75, 65, DataGridViewContentAlignment.MiddleRight, sortable: false);
        UiHelper.SetColumn(_grid, nameof(DepartmentSummaryRow.Appointments), "Appointments", "N0", 90, 80, DataGridViewContentAlignment.MiddleRight, sortable: false);
    }

    private void ApplyRevenueHeaders()
    {
        UiHelper.SetColumn(_grid, nameof(RevenueRow.PaymentMethod), "Payment Method", fillWeight: 130, sortable: false);
        UiHelper.SetColumn(_grid, nameof(RevenueRow.Payments), "Payments", "N0", 85, 70, DataGridViewContentAlignment.MiddleRight, sortable: false);
        UiHelper.SetColumn(_grid, nameof(RevenueRow.TotalPaid), "Total Paid", "N2", 100, 85, DataGridViewContentAlignment.MiddleRight, sortable: false);
    }

    private void ApplyAdmissionHeaders()
    {
        UiHelper.SetColumn(_grid, nameof(AdmissionSummaryRow.Ward), "Ward", fillWeight: 130, sortable: false);
        UiHelper.SetColumn(_grid, nameof(AdmissionSummaryRow.AdmissionsInPeriod), "Admitted (period)", "N0", 95, 80, DataGridViewContentAlignment.MiddleRight, sortable: false);
        UiHelper.SetColumn(_grid, nameof(AdmissionSummaryRow.CurrentlyActive), "Active Now", "N0", 85, 75, DataGridViewContentAlignment.MiddleRight, sortable: false);
        UiHelper.SetColumn(_grid, nameof(AdmissionSummaryRow.DischargedInPeriod), "Discharged", "N0", 85, 75, DataGridViewContentAlignment.MiddleRight, sortable: false);
        UiHelper.SetColumn(_grid, nameof(AdmissionSummaryRow.AverageStayDays), "Avg Stay (days)", "N1", 95, 85, DataGridViewContentAlignment.MiddleRight, sortable: false);
    }

    private void ApplyOutstandingHeaders()
    {
        UiHelper.SetColumn(_grid, nameof(OutstandingBillRow.BillId), "Bill #", fillWeight: 48, minWidth: 50, sortable: false);
        UiHelper.SetColumn(_grid, nameof(OutstandingBillRow.BillDate), "Bill Date", "yyyy-MM-dd", 85, sortable: false);
        UiHelper.SetColumn(_grid, nameof(OutstandingBillRow.PatientName), "Patient", fillWeight: 115, sortable: false);
        UiHelper.SetColumn(_grid, nameof(OutstandingBillRow.ServiceDescription), "Service", fillWeight: 135, sortable: false);
        UiHelper.SetColumn(_grid, nameof(OutstandingBillRow.TotalAmount), "Total", "N2", 75, 65, DataGridViewContentAlignment.MiddleRight, sortable: false);
        UiHelper.SetColumn(_grid, nameof(OutstandingBillRow.PaidAmount), "Paid", "N2", 75, 65, DataGridViewContentAlignment.MiddleRight, sortable: false);
        UiHelper.SetColumn(_grid, nameof(OutstandingBillRow.OutstandingBalance), "Balance", "N2", 80, 70, DataGridViewContentAlignment.MiddleRight, sortable: false);
        UiHelper.SetColumn(_grid, nameof(OutstandingBillRow.Status), "Status", fillWeight: 72, minWidth: 68, sortable: false);
        UiHelper.SetColumn(_grid, nameof(OutstandingBillRow.DaysOpen), "Days Open", "N0", 68, 65, DataGridViewContentAlignment.MiddleRight, sortable: false);
    }
}
