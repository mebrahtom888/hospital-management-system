using System.Reflection;
using HospitalManagementSystem.Utilities;

namespace HospitalManagementSystem.Ui;

/// <summary>
/// Shared typography, control factories, DataGridView formatting, sorting,
/// error banners, and async busy-state helpers for all WinForms views.
/// </summary>
public static class UiHelper
{
    public static readonly Font TitleFont = new("Segoe UI", 16F, FontStyle.Bold);
    public static readonly Font SubtitleFont = new("Segoe UI", 9F, FontStyle.Regular);
    public static readonly Font SectionFont = new("Segoe UI", 11F, FontStyle.Bold);
    public static readonly Font BodyFont = new("Segoe UI", 9.5F, FontStyle.Regular);
    public static readonly Font BodyBoldFont = new("Segoe UI", 9.5F, FontStyle.Bold);
    public static readonly Font FieldLabelFont = new("Segoe UI", 9F, FontStyle.Bold);
    public static readonly Font SmallFont = new("Segoe UI", 8.5F, FontStyle.Regular);
    public static readonly Font SmallBoldFont = new("Segoe UI", 8.5F, FontStyle.Bold);
    public static readonly Font KpiTitleFont = new("Segoe UI", 9F, FontStyle.Regular);
    public static readonly Font KpiValueFont = new("Segoe UI", 22F, FontStyle.Bold);

    public static Button CreateButton(
        string text,
        Color backColor,
        Color foreColor,
        int width = 104,
        int height = 34,
        bool bold = false)
    {
        var btn = new Button
        {
            Text = text,
            Size = new Size(width, height),
            FlatStyle = FlatStyle.Flat,
            BackColor = backColor,
            ForeColor = foreColor,
            Font = bold ? BodyBoldFont : BodyFont,
            Cursor = Cursors.Hand,
            TabStop = true,
            UseVisualStyleBackColor = false,
            Margin = new Padding(0, 0, 8, 0)
        };
        btn.FlatAppearance.BorderSize = 1;
        btn.FlatAppearance.BorderColor = backColor == AppTheme.Surface ? AppTheme.Border : backColor;
        return btn;
    }

    public static Button CreatePrimaryButton(string text, int width = 104, int height = 34)
        => CreateButton(text, AppTheme.Primary, Color.White, width, height, bold: true);

    public static Button CreateSecondaryButton(string text, int width = 100, int height = 34)
        => CreateButton(text, AppTheme.Surface, AppTheme.TextDark, width, height);

    public static Button CreateAccentButton(string text, int width = 120, int height = 34)
        => CreateButton(text, AppTheme.Accent, Color.White, width, height, bold: true);

    public static Button CreateDangerButton(string text, int width = 100, int height = 34)
    {
        var btn = CreateButton(text, AppTheme.Surface, AppTheme.Danger, width, height);
        btn.FlatAppearance.BorderColor = AppTheme.Border;
        return btn;
    }

    public static Label CreateFieldLabel(string text) => new()
    {
        Text = text,
        AutoSize = true,
        ForeColor = AppTheme.TextDark,
        Font = FieldLabelFont,
        Margin = new Padding(0, 8, 0, 3)
    };

    public static TextBox CreateTextBox(int maxLength = 100, bool readOnly = false, string? placeholder = null)
    {
        var box = new TextBox
        {
            Dock = DockStyle.Fill,
            Font = BodyFont,
            MaxLength = maxLength,
            ReadOnly = readOnly,
            BackColor = readOnly ? AppTheme.SurfaceAlt : AppTheme.Surface,
            Margin = new Padding(0, 0, 0, 2)
        };

        if (!string.IsNullOrEmpty(placeholder))
        {
            box.PlaceholderText = placeholder;
        }

        return box;
    }

    public static TextBox CreateMultilineTextBox(int maxLength = 250, int height = 64) => new()
    {
        Dock = DockStyle.Fill,
        Font = BodyFont,
        Multiline = true,
        ScrollBars = ScrollBars.Vertical,
        MaxLength = maxLength,
        Height = height,
        MinimumSize = new Size(0, height),
        Margin = new Padding(0, 0, 0, 2)
    };

    public static ComboBox CreateComboBox(bool dropDownList = true) => new()
    {
        Dock = DockStyle.Fill,
        Font = BodyFont,
        DropDownStyle = dropDownList ? ComboBoxStyle.DropDownList : ComboBoxStyle.DropDown,
        Margin = new Padding(0, 0, 0, 2)
    };

    public static DateTimePicker CreateDatePicker(string customFormat = "yyyy-MM-dd") => new()
    {
        Dock = DockStyle.Fill,
        Font = BodyFont,
        Format = DateTimePickerFormat.Custom,
        CustomFormat = customFormat,
        Margin = new Padding(0, 0, 0, 2)
    };

    public static (Panel Container, Label Label) CreateErrorBanner()
    {
        var label = new Label
        {
            Dock = DockStyle.Fill,
            AutoSize = true,
            MaximumSize = new Size(320, 0),
            ForeColor = AppTheme.Danger,
            Font = SmallFont,
            Padding = new Padding(2)
        };

        var panel = new Panel
        {
            Dock = DockStyle.Fill,
            AutoSize = true,
            AutoSizeMode = AutoSizeMode.GrowAndShrink,
            BackColor = AppTheme.DangerLight,
            Padding = new Padding(10, 8, 10, 8),
            Margin = new Padding(0, 10, 0, 4),
            Visible = false
        };
        panel.Controls.Add(label);
        panel.SizeChanged += (_, _) =>
        {
            var maxW = Math.Max(180, panel.ClientSize.Width - 20);
            label.MaximumSize = new Size(maxW, 0);
        };

        return (panel, label);
    }

    public static void SetErrorBanner(Panel container, Label label, string message)
    {
        if (string.IsNullOrWhiteSpace(message))
        {
            label.Text = string.Empty;
            container.Visible = false;
            return;
        }

        label.Text = message;
        container.Visible = true;
    }

    /// <summary>
    /// Creates a <see cref="SplitContainer"/> whose min sizes and splitter distance
    /// are applied once laid out to a sufficient size, avoiding WinForms' default
    /// 150x100 initial bounds throwing <see cref="InvalidOperationException"/>.
    /// </summary>
    public static SplitContainer CreateSplitContainer(
        int splitterDistance,
        int panel1MinSize,
        int panel2MinSize,
        Orientation orientation = Orientation.Vertical,
        FixedPanel fixedPanel = FixedPanel.Panel1,
        Padding? padding = null)
    {
        var split = new SplitContainer
        {
            Dock = DockStyle.Fill,
            Orientation = orientation,
            FixedPanel = fixedPanel,
            Panel1MinSize = 0,
            Panel2MinSize = 0,
            Padding = padding ?? Padding.Empty
        };

        var applied = false;
        void ApplyConstraints(object? sender, EventArgs e)
        {
            if (applied)
            {
                return;
            }

            var extent = orientation == Orientation.Vertical ? split.Width : split.Height;
            var minExtent = panel1MinSize + panel2MinSize + split.SplitterWidth;
            if (extent < minExtent)
            {
                return;
            }

            applied = true;
            split.SizeChanged -= ApplyConstraints;

            var maxDistance = Math.Max(panel1MinSize, extent - panel2MinSize - split.SplitterWidth);
            split.SplitterDistance = Math.Clamp(splitterDistance, panel1MinSize, maxDistance);
            split.Panel1MinSize = panel1MinSize;
            split.Panel2MinSize = panel2MinSize;
        }

        split.SizeChanged += ApplyConstraints;
        return split;
    }

    public static Panel CreateSearchStrip(
        TextBox searchBox,
        string placeholder,
        int searchWidth,
        Label countLabel,
        Func<Task> onSearch,
        Func<Task> onReset,
        out Button searchButton,
        params ComboBox[] filters)
    {
        var strip = new Panel
        {
            Dock = DockStyle.Top,
            Height = 52,
            BackColor = AppTheme.SurfaceAlt,
            Padding = new Padding(16, 10, 16, 10)
        };

        var flow = new FlowLayoutPanel
        {
            Dock = DockStyle.Fill,
            FlowDirection = FlowDirection.LeftToRight,
            WrapContents = false
        };

        searchBox.Size = new Size(searchWidth, 28);
        searchBox.MaxLength = 100;
        searchBox.PlaceholderText = placeholder;
        searchBox.Margin = new Padding(0, 2, 8, 0);
        searchBox.KeyDown += async (_, e) =>
        {
            if (e.KeyCode == Keys.Enter)
            {
                e.SuppressKeyPress = true;
                await onSearch();
            }
        };
        flow.Controls.Add(searchBox);

        foreach (var filter in filters)
        {
            filter.DropDownStyle = ComboBoxStyle.DropDownList;
            filter.Margin = new Padding(0, 1, 8, 0);
            flow.Controls.Add(filter);
        }

        searchButton = CreatePrimaryButton("Search", 84, 30);
        searchButton.Margin = new Padding(0, 1, 8, 0);
        var btnSearchLocal = searchButton;
        btnSearchLocal.Click += async (_, _) => await onSearch();

        var btnReset = CreateSecondaryButton(filters.Length > 0 ? "Reset" : "Clear", 76, 30);
        btnReset.Margin = new Padding(0, 1, 0, 0);
        btnReset.Click += async (_, _) => await onReset();

        flow.Controls.Add(btnSearchLocal);
        flow.Controls.Add(btnReset);

        countLabel.AutoSize = false;
        countLabel.Dock = DockStyle.Right;
        countLabel.Width = 140;
        countLabel.TextAlign = ContentAlignment.MiddleRight;
        countLabel.ForeColor = AppTheme.TextMuted;
        countLabel.Font = SmallFont;

        strip.Controls.Add(flow);
        strip.Controls.Add(countLabel);
        return strip;
    }

    public static Panel CreateActionToolbar(Button refreshButton, params Control[] leftActions)
    {
        var toolbar = new Panel
        {
            Dock = DockStyle.Top,
            Height = 50,
            BackColor = AppTheme.Surface,
            Padding = new Padding(16, 9, 16, 9)
        };

        var flow = new FlowLayoutPanel
        {
            Dock = DockStyle.Fill,
            FlowDirection = FlowDirection.LeftToRight,
            WrapContents = false
        };

        foreach (var ctrl in leftActions)
        {
            flow.Controls.Add(ctrl);
        }

        refreshButton.Dock = DockStyle.Right;
        refreshButton.Margin = Padding.Empty;

        toolbar.Controls.Add(flow);
        toolbar.Controls.Add(refreshButton);
        return toolbar;
    }

    public static void AttachRowDoubleClick(DataGridView grid, Action onRowDoubleClick)
    {
        grid.CellDoubleClick += (_, e) =>
        {
            if (e.RowIndex >= 0)
            {
                onRowDoubleClick();
            }
        };
    }

    public static void ConfigureGrid(DataGridView grid, int rowHeight = 32)
    {
        grid.Dock = DockStyle.Fill;
        grid.ReadOnly = true;
        grid.AllowUserToAddRows = false;
        grid.AllowUserToDeleteRows = false;
        grid.AllowUserToResizeRows = false;
        grid.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
        grid.MultiSelect = false;
        grid.RowHeadersVisible = false;
        grid.BackgroundColor = AppTheme.Surface;
        grid.BorderStyle = BorderStyle.FixedSingle;
        grid.CellBorderStyle = DataGridViewCellBorderStyle.SingleHorizontal;
        grid.GridColor = AppTheme.Border;
        grid.EnableHeadersVisualStyles = false;
        grid.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;
        grid.ColumnHeadersHeightSizeMode = DataGridViewColumnHeadersHeightSizeMode.DisableResizing;
        grid.ColumnHeadersHeight = 36;
        grid.RowTemplate.Height = rowHeight;

        grid.ColumnHeadersDefaultCellStyle.BackColor = AppTheme.SurfaceAlt;
        grid.ColumnHeadersDefaultCellStyle.ForeColor = AppTheme.TextDark;
        grid.ColumnHeadersDefaultCellStyle.Font = FieldLabelFont;
        grid.ColumnHeadersDefaultCellStyle.Padding = new Padding(8, 0, 8, 0);

        grid.DefaultCellStyle.BackColor = AppTheme.Surface;
        grid.DefaultCellStyle.ForeColor = AppTheme.TextDark;
        grid.DefaultCellStyle.Font = BodyFont;
        grid.DefaultCellStyle.Padding = new Padding(8, 0, 8, 0);
        grid.DefaultCellStyle.SelectionBackColor = Color.FromArgb(212, 229, 248);
        grid.DefaultCellStyle.SelectionForeColor = AppTheme.TextDark;
        grid.AlternatingRowsDefaultCellStyle.BackColor = Color.FromArgb(249, 250, 252);

        // Reduce flicker during refreshes and scrolling.
        typeof(DataGridView)
            .GetProperty("DoubleBuffered", BindingFlags.Instance | BindingFlags.NonPublic)
            ?.SetValue(grid, true);
    }

    public static void SetColumn(
        DataGridView grid,
        string columnName,
        string header,
        string? format = null,
        float fillWeight = 100f,
        int minWidth = 55,
        DataGridViewContentAlignment? alignment = null,
        bool sortable = true)
    {
        if (!grid.Columns.Contains(columnName))
        {
            return;
        }

        var column = grid.Columns[columnName];
        column.HeaderText = header;
        column.FillWeight = fillWeight;
        column.MinimumWidth = minWidth;
        column.SortMode = sortable
            ? DataGridViewColumnSortMode.Programmatic
            : DataGridViewColumnSortMode.NotSortable;

        if (format is not null)
        {
            column.DefaultCellStyle.Format = format;
        }

        if (alignment is not null)
        {
            column.DefaultCellStyle.Alignment = alignment.Value;
        }
    }

    public static void HideColumns(DataGridView grid, params string[] columnNames)
    {
        foreach (var name in columnNames)
        {
            if (grid.Columns.Contains(name))
            {
                grid.Columns[name].Visible = false;
            }
        }
    }

    /// <summary>
    /// Enables click-to-sort on column headers for any list-bound DataGridView.
    /// </summary>
    public static void AttachColumnSorting<T>(
        DataGridView grid,
        Func<IReadOnlyList<T>> getRows,
        Action<IReadOnlyList<T>> bindSortedRows)
    {
        string? lastProperty = null;
        var ascending = true;

        grid.ColumnHeaderMouseClick += (_, e) =>
        {
            if (e.ColumnIndex < 0 || e.ColumnIndex >= grid.Columns.Count)
            {
                return;
            }

            var column = grid.Columns[e.ColumnIndex];
            if (column.SortMode == DataGridViewColumnSortMode.NotSortable)
            {
                return;
            }

            var propName = column.DataPropertyName;
            if (string.IsNullOrEmpty(propName))
            {
                return;
            }

            var prop = typeof(T).GetProperty(propName);
            if (prop is null)
            {
                return;
            }

            var rows = getRows();
            if (rows.Count <= 1)
            {
                return;
            }

            ascending = lastProperty == propName ? !ascending : true;
            lastProperty = propName;

            var sorted = ascending
                ? rows.OrderBy(r => prop.GetValue(r)).ToList()
                : rows.OrderByDescending(r => prop.GetValue(r)).ToList();

            bindSortedRows(sorted);

            if (grid.Columns.Contains(column.Name))
            {
                grid.Columns[column.Name].HeaderCell.SortGlyphDirection =
                    ascending ? SortOrder.Ascending : SortOrder.Descending;
            }
        };
    }

    /// <summary>
    /// Colors status cells (Scheduled/Completed/Cancelled, Active/Discharged,
    /// Unpaid/Partial/Paid, Yes/No) cleanly so status is scannable at a glance.
    /// </summary>
    public static void AttachStatusFormatting(DataGridView grid, params string[] statusColumns)
    {
        var targets = new HashSet<string>(statusColumns, StringComparer.Ordinal);

        grid.CellFormatting += (_, e) =>
        {
            if (e.RowIndex < 0 || e.ColumnIndex < 0 || e.Value is null || e.CellStyle is null)
            {
                return;
            }

            var col = grid.Columns[e.ColumnIndex];
            if (!targets.Contains(col.Name) && !targets.Contains(col.DataPropertyName))
            {
                return;
            }

            var raw = e.Value is bool b ? (b ? "Active" : "Disabled") : e.Value.ToString() ?? string.Empty;
            if (e.Value is bool && e.DesiredType == typeof(string))
            {
                e.Value = raw;
                e.FormattingApplied = true;
            }

            var (bg, fg) = raw switch
            {
                "Scheduled" => (AppTheme.InfoLight, AppTheme.Info),
                "Completed" or "Paid" or "Active" => (AppTheme.SuccessLight, AppTheme.Success),
                "Partial" => (AppTheme.WarningLight, AppTheme.Warning),
                "Cancelled" or "Unpaid" or "Disabled" => (AppTheme.DangerLight, AppTheme.Danger),
                "Discharged" => (AppTheme.SurfaceAlt, AppTheme.TextMuted),
                _ => (Color.Empty, Color.Empty)
            };

            if (bg != Color.Empty)
            {
                e.CellStyle.BackColor = bg;
                e.CellStyle.ForeColor = fg;
                e.CellStyle.Font = SmallBoldFont;
                e.CellStyle.Alignment = DataGridViewContentAlignment.MiddleCenter;
            }
        };
    }

    public static async Task RunBusyAsync(Control host, Func<Task> action, params Control[] controlsToLock)
    {
        foreach (var ctrl in controlsToLock)
        {
            ctrl.Enabled = false;
        }

        host.UseWaitCursor = true;
        try
        {
            await action();
        }
        finally
        {
            host.UseWaitCursor = false;
            foreach (var ctrl in controlsToLock)
            {
                ctrl.Enabled = true;
            }
        }
    }

    public static void ShowUnexpectedError(IWin32Window? owner, string context, Exception ex)
    {
        AppLogger.LogError(context, ex);
        var isConnection = ex is System.Data.Common.DbException
                           || ex.InnerException is System.Data.Common.DbException;

        if (isConnection)
        {
            MessageBox.Show(
                owner,
                "Cannot reach the database server.\n\n" +
                "Verify that SQL Server is running and the connection string in appsettings.json is valid.",
                "Database Connection Error",
                MessageBoxButtons.OK,
                MessageBoxIcon.Error);
            return;
        }

        MessageBox.Show(
            owner,
            $"Unexpected error:\n\n{ex.Message}",
            "Error",
            MessageBoxButtons.OK,
            MessageBoxIcon.Error);
    }

    public static void ExportGridToCsv(IWin32Window owner, DataGridView grid, string filePrefix)
    {
        if (grid.Rows.Count == 0)
        {
            MessageBox.Show(owner, "There is nothing to export.", "Export CSV",
                MessageBoxButtons.OK, MessageBoxIcon.Information);
            return;
        }

        using var dialog = new SaveFileDialog
        {
            Filter = "CSV files (*.csv)|*.csv|All files (*.*)|*.*",
            FileName = $"{filePrefix}_{DateTime.Now:yyyyMMdd_HHmmss}.csv",
            Title = "Export to CSV"
        };

        if (dialog.ShowDialog(owner) != DialogResult.OK)
        {
            return;
        }

        try
        {
            var visibleColumns = grid.Columns.Cast<DataGridViewColumn>()
                .Where(c => c.Visible)
                .ToList();

            var builder = new System.Text.StringBuilder();
            builder.AppendLine(string.Join(",", visibleColumns.Select(c => CsvHelper.EscapeCell(c.HeaderText))));

            foreach (DataGridViewRow row in grid.Rows)
            {
                var cells = visibleColumns.Select(c =>
                {
                    var value = row.Cells[c.Index].FormattedValue?.ToString() ?? string.Empty;
                    return CsvHelper.EscapeCell(value);
                });
                builder.AppendLine(string.Join(",", cells));
            }

            File.WriteAllText(dialog.FileName, builder.ToString(), System.Text.Encoding.UTF8);

            MessageBox.Show(
                owner,
                $"Exported {grid.Rows.Count} row(s) to:\n{dialog.FileName}",
                "Export Complete",
                MessageBoxButtons.OK,
                MessageBoxIcon.Information);
        }
        catch (Exception ex)
        {
            MessageBox.Show(owner, $"Export failed:\n\n{ex.Message}", "Export Error",
                MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }

    public static bool TryParseAmount(string text, out decimal amount)
        => decimal.TryParse(text, System.Globalization.NumberStyles.Number, System.Globalization.CultureInfo.CurrentCulture, out amount)
           || decimal.TryParse(text, System.Globalization.NumberStyles.Number, System.Globalization.CultureInfo.InvariantCulture, out amount);
}
