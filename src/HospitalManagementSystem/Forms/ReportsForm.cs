using System.Text;
using HospitalManagementSystem.Services;
using HospitalManagementSystem.Utilities;

namespace HospitalManagementSystem.Forms;

/// <summary>
/// Read-only analytics screen: pick a report and a date range, then
/// generate. Shows KPI cards, a detail grid and can export the visible
/// grid to CSV. All work happens in <see cref="IReportService"/>.
/// </summary>
public class ReportsForm : Form
{
    private const int ReportAppointmentsByStatus = 0;
    private const int ReportDoctorWorkload = 1;
    private const int ReportDepartmentSummary = 2;
    private const int ReportBillingRevenue = 3;

    private readonly IReportService _service;

    private readonly ComboBox _cboReport = new();
    private readonly DateTimePicker _dtpFrom = new();
    private readonly DateTimePicker _dtpTo = new();
    private readonly Label _lblStatus = new();

    private readonly Label _lblPatientsValue = new();
    private readonly Label _lblDoctorsValue = new();
    private readonly Label _lblAppointmentsValue = new();
    private readonly Label _lblBilledValue = new();
    private readonly Label _lblCollectedValue = new();

    private readonly DataGridView _grid = new();

    public ReportsForm(IReportService service)
    {
        _service = service;
        BuildUi();
    }

    private void BuildUi()
    {
        Text = "Hospital Management System - Reports";
        Size = new Size(1240, 780);
        MinimumSize = new Size(1040, 680);
        StartPosition = FormStartPosition.CenterParent;
        BackColor = AppTheme.Background;
        Font = new Font("Segoe UI", 9.5F);

        // ---------------------------------------------------------------- header
        var header = new Panel { Dock = DockStyle.Top, Height = 60, BackColor = AppTheme.Surface };

        var lblTitle = new Label
        {
            Text = "Reports & Analytics",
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

        // ------------------------------------------------------------ filter bar
        var filterStrip = new Panel { Dock = DockStyle.Top, Height = 54, BackColor = AppTheme.SurfaceAlt };

        var lblReport = new Label
        {
            Text = "Report:",
            AutoSize = true,
            Location = new Point(20, 19),
            ForeColor = AppTheme.TextDark
        };

        _cboReport.Location = new Point(78, 15);
        _cboReport.Size = new Size(230, 30);
        _cboReport.DropDownStyle = ComboBoxStyle.DropDownList;
        _cboReport.Items.AddRange(new object[]
        {
            "Appointments by Status",
            "Doctor Workload",
            "Department Summary",
            "Billing & Revenue"
        });
        _cboReport.SelectedIndex = 0;

        var lblFrom = new Label
        {
            Text = "From:",
            AutoSize = true,
            Location = new Point(326, 19),
            ForeColor = AppTheme.TextDark
        };

        _dtpFrom.Location = new Point(370, 15);
        _dtpFrom.Size = new Size(116, 30);
        _dtpFrom.Format = DateTimePickerFormat.Custom;
        _dtpFrom.CustomFormat = "yyyy-MM-dd";
        _dtpFrom.MinDate = new DateTime(1900, 1, 1);
        _dtpFrom.MaxDate = new DateTime(2100, 12, 31);
        _dtpFrom.Value = DateTime.Today.AddMonths(-1);

        var lblTo = new Label
        {
            Text = "To:",
            AutoSize = true,
            Location = new Point(498, 19),
            ForeColor = AppTheme.TextDark
        };

        _dtpTo.Location = new Point(524, 15);
        _dtpTo.Size = new Size(116, 30);
        _dtpTo.Format = DateTimePickerFormat.Custom;
        _dtpTo.CustomFormat = "yyyy-MM-dd";
        _dtpTo.MinDate = new DateTime(1900, 1, 1);
        _dtpTo.MaxDate = new DateTime(2100, 12, 31);
        _dtpTo.Value = DateTime.Today.AddDays(7);

        var btnGenerate = CreateButton("Generate", 654, 11, 104, 32, AppTheme.Primary, Color.White);
        btnGenerate.Font = new Font("Segoe UI", 9.5F, FontStyle.Bold);
        btnGenerate.Click += async (_, _) => await GenerateAsync();

        var btnExport = CreateButton("Export CSV", 768, 11, 110, 32, AppTheme.Surface, AppTheme.TextDark);
        btnExport.FlatAppearance.BorderColor = AppTheme.Border;
        btnExport.Click += (_, _) => ExportCsv();

        var lblHint = new Label
        {
            Text = "Both dates are inclusive",
            AutoSize = true,
            Location = new Point(896, 19),
            ForeColor = AppTheme.TextMuted,
            Font = new Font("Segoe UI", 8.5F)
        };

        filterStrip.Controls.Add(lblReport);
        filterStrip.Controls.Add(_cboReport);
        filterStrip.Controls.Add(lblFrom);
        filterStrip.Controls.Add(_dtpFrom);
        filterStrip.Controls.Add(lblTo);
        filterStrip.Controls.Add(_dtpTo);
        filterStrip.Controls.Add(btnGenerate);
        filterStrip.Controls.Add(btnExport);
        filterStrip.Controls.Add(lblHint);

        // ----------------------------------------------------------- KPI cards
        var cards = new FlowLayoutPanel
        {
            Dock = DockStyle.Top,
            Height = 96,
            FlowDirection = FlowDirection.LeftToRight,
            WrapContents = false,
            Padding = new Padding(24, 10, 0, 0),
            BackColor = AppTheme.Background
        };

        var cardPanels = new[]
        {
            CreateCard("Total Patients", _lblPatientsValue),
            CreateCard("Total Doctors", _lblDoctorsValue),
            CreateCard("Appointments (period)", _lblAppointmentsValue),
            CreateCard("Billed (period)", _lblBilledValue),
            CreateCard("Collected (period)", _lblCollectedValue)
        };

        foreach (var card in cardPanels)
        {
            cards.Controls.Add(card);
        }

        // Cards share the available width so nothing is clipped when resizing.
        cards.SizeChanged += (_, _) =>
        {
            const int gap = 14;
            var available = cards.ClientSize.Width - 24 - (cardPanels.Length - 1) * gap;
            var width = Math.Max(150, available / cardPanels.Length);

            foreach (var card in cardPanels)
            {
                card.Width = width;
            }
        };

        // ------------------------------------------------------------ status bar
        _lblStatus.Dock = DockStyle.Fill;
        _lblStatus.BackColor = AppTheme.SurfaceAlt;
        _lblStatus.ForeColor = AppTheme.TextMuted;
        _lblStatus.Padding = new Padding(20, 6, 0, 0);
        _lblStatus.Text = "Choose a report and press Generate.";

        var statusBar = new Panel { Dock = DockStyle.Bottom, Height = 30, BackColor = AppTheme.SurfaceAlt };
        statusBar.Controls.Add(_lblStatus);

        // ----------------------------------------------------------------- grid
        var gridPanel = new Panel { Dock = DockStyle.Fill, Padding = new Padding(14, 4, 14, 8) };
        ConfigureGrid(_grid);
        gridPanel.Controls.Add(_grid);

        // Dock order: last control added is laid out first.
        Controls.Add(gridPanel);
        Controls.Add(statusBar);
        Controls.Add(cards);
        Controls.Add(filterStrip);
        Controls.Add(header);
    }

    protected override async void OnShown(EventArgs e)
    {
        base.OnShown(e);
        await GenerateAsync();
    }

    // ------------------------------------------------------------- operations

    private async Task GenerateAsync()
    {
        var from = _dtpFrom.Value.Date;
        var to = _dtpTo.Value.Date;

        if (to < from)
        {
            MessageBox.Show(this, "The 'To' date cannot be before the 'From' date.",
                "Invalid Range", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return;
        }

        try
        {
            var summary = await _service.GetSummaryAsync(from, to);
            _lblPatientsValue.Text = summary.TotalPatients.ToString("N0");
            _lblDoctorsValue.Text = summary.TotalDoctors.ToString("N0");
            _lblAppointmentsValue.Text = summary.AppointmentsInPeriod.ToString("N0");
            _lblBilledValue.Text = summary.BilledInPeriod.ToString("N2");
            _lblCollectedValue.Text = summary.CollectedInPeriod.ToString("N2");

            switch (_cboReport.SelectedIndex)
            {
                case ReportAppointmentsByStatus:
                    Bind(await _service.GetAppointmentStatusReportAsync(from, to), ApplyStatusHeaders);
                    break;
                case ReportDoctorWorkload:
                    Bind(await _service.GetDoctorWorkloadReportAsync(from, to), ApplyWorkloadHeaders);
                    break;
                case ReportDepartmentSummary:
                    Bind(await _service.GetDepartmentReportAsync(from, to), ApplyDepartmentHeaders);
                    break;
                default:
                    Bind(await _service.GetRevenueReportAsync(from, to), ApplyRevenueHeaders);
                    break;
            }

            _lblStatus.Text =
                $"Report: {_cboReport.SelectedItem} · Period {from:yyyy-MM-dd} to {to:yyyy-MM-dd} · " +
                $"Outstanding overall: {summary.OutstandingTotal:N2} · " +
                $"Generated {DateTime.Now:HH:mm:ss}";
        }
        catch (Exception ex)
        {
            AppLogger.LogError("UI (ReportsForm)", ex);
            _lblStatus.Text = "Report could not be generated.";
            MessageBox.Show(this,
                $"Could not generate the report:\n\n{ex.Message}", "Report Error",
                MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }

    private void Bind<T>(IReadOnlyList<T> rows, Action applyHeaders)
    {
        _grid.DataSource = rows.ToList();
        applyHeaders();
    }

    private void ExportCsv()
    {
        if (_grid.Rows.Count == 0)
        {
            MessageBox.Show(this, "There is nothing to export - generate a report first.",
                "Export CSV", MessageBoxButtons.OK, MessageBoxIcon.Information);
            return;
        }

        using var dialog = new SaveFileDialog
        {
            Filter = "CSV files (*.csv)|*.csv|All files (*.*)|*.*",
            FileName = $"hms_report_{DateTime.Now:yyyyMMdd_HHmmss}.csv",
            Title = "Export Report"
        };

        if (dialog.ShowDialog(this) != DialogResult.OK)
        {
            return;
        }

        try
        {
            var visibleColumns = _grid.Columns.Cast<DataGridViewColumn>()
                .Where(c => c.Visible)
                .ToList();

            var builder = new StringBuilder();
            builder.AppendLine(string.Join(",", visibleColumns.Select(c => Csv(c.HeaderText))));

            foreach (DataGridViewRow row in _grid.Rows)
            {
                var cells = visibleColumns.Select(c =>
                {
                    var value = row.Cells[c.Index].FormattedValue?.ToString() ?? string.Empty;
                    return Csv(value);
                });

                builder.AppendLine(string.Join(",", cells));
            }

            File.WriteAllText(dialog.FileName, builder.ToString(), Encoding.UTF8);

            MessageBox.Show(this,
                $"Exported {_grid.Rows.Count} row(s) to:\n{dialog.FileName}",
                "Export Complete", MessageBoxButtons.OK, MessageBoxIcon.Information);
        }
        catch (Exception ex)
        {
            MessageBox.Show(this, $"Export failed:\n\n{ex.Message}", "Export Error",
                MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }

    private static string Csv(string value)
    {
        return value.Contains(',') || value.Contains('"') || value.Contains('\n') || value.Contains('\r')
            ? "\"" + value.Replace("\"", "\"\"") + "\""
            : value;
    }

    // ------------------------------------------------------------- UI helpers

    private static Panel CreateCard(string title, Label valueLabel)
    {
        var card = new Panel
        {
            Size = new Size(200, 76),
            Margin = new Padding(0, 0, 14, 0),
            BackColor = AppTheme.Surface
        };

        var lblTitle = new Label
        {
            Text = title,
            Font = new Font("Segoe UI", 9F),
            ForeColor = AppTheme.TextMuted,
            AutoSize = true,
            Location = new Point(14, 10)
        };

        valueLabel.Text = "-";
        valueLabel.Font = new Font("Segoe UI", 20F, FontStyle.Bold);
        valueLabel.ForeColor = AppTheme.Primary;
        valueLabel.AutoSize = true;
        valueLabel.Location = new Point(12, 32);

        card.Controls.Add(lblTitle);
        card.Controls.Add(valueLabel);
        return card;
    }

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

    // Per-report column titles.

    private void ApplyStatusHeaders()
    {
        SetHeader(nameof(StatusCountRow.Status), "Status");
        SetHeader(nameof(StatusCountRow.Count), "Appointments", "N0");
    }

    private void ApplyWorkloadHeaders()
    {
        SetHeader(nameof(DoctorWorkloadRow.DoctorName), "Doctor");
        SetHeader(nameof(DoctorWorkloadRow.DepartmentName), "Department");
        SetHeader(nameof(DoctorWorkloadRow.Total), "Total", "N0");
        SetHeader(nameof(DoctorWorkloadRow.Scheduled), "Scheduled", "N0");
        SetHeader(nameof(DoctorWorkloadRow.Completed), "Completed", "N0");
        SetHeader(nameof(DoctorWorkloadRow.Cancelled), "Cancelled", "N0");
    }

    private void ApplyDepartmentHeaders()
    {
        SetHeader(nameof(DepartmentSummaryRow.DepartmentName), "Department");
        SetHeader(nameof(DepartmentSummaryRow.Location), "Location");
        SetHeader(nameof(DepartmentSummaryRow.Doctors), "Doctors", "N0");
        SetHeader(nameof(DepartmentSummaryRow.Appointments), "Appointments", "N0");
    }

    private void ApplyRevenueHeaders()
    {
        SetHeader(nameof(RevenueRow.PaymentMethod), "Payment Method");
        SetHeader(nameof(RevenueRow.Payments), "Payments", "N0");
        SetHeader(nameof(RevenueRow.TotalPaid), "Total Paid", "N2");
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
