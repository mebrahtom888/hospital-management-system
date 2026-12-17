using HospitalManagementSystem.Utilities;

namespace HospitalManagementSystem.Ui;

/// <summary>
/// Shared modal dialog shell providing consistent header styling,
/// scrollable 2-row-per-field form layout, inline validation error banner,
/// and Save/Cancel footer buttons with async busy locking.
/// </summary>
public abstract class BaseModalForm : Form
{
    private readonly Label _lblTitle = new();
    private readonly Panel _errorPanel;
    private readonly Label _errorLabel;
    private readonly Button _btnPrimary;
    private readonly Button _btnCancel;
    private readonly bool _readOnly;

    protected TableLayoutPanel Fields { get; }
    protected Button PrimaryButton => _btnPrimary;

    protected BaseModalForm(
        string title,
        string primaryButtonText = "Save",
        int width = 460,
        int maxHeight = 640,
        bool readOnly = false)
    {
        _readOnly = readOnly;

        Text = title;
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        MinimizeBox = false;
        ShowInTaskbar = false;
        StartPosition = FormStartPosition.CenterParent;
        BackColor = AppTheme.Surface;
        Font = UiHelper.BodyFont;
        ClientSize = new Size(width, Math.Min(maxHeight, 560));

        // ----- Header ---------------------------------------------------------
        var header = new Panel
        {
            Dock = DockStyle.Top,
            Height = 50,
            BackColor = AppTheme.Surface,
            Padding = new Padding(20, 0, 20, 0)
        };
        _lblTitle.Text = title;
        _lblTitle.Font = UiHelper.SectionFont;
        _lblTitle.ForeColor = AppTheme.TextDark;
        _lblTitle.Dock = DockStyle.Fill;
        _lblTitle.TextAlign = ContentAlignment.MiddleLeft;
        var headerBorder = new Panel { Dock = DockStyle.Bottom, Height = 1, BackColor = AppTheme.Border };
        header.Controls.Add(_lblTitle);
        header.Controls.Add(headerBorder);

        // ----- Body -----------------------------------------------------------
        var body = new Panel
        {
            Dock = DockStyle.Fill,
            AutoScroll = true,
            Padding = new Padding(20, 12, 20, 14),
            BackColor = AppTheme.Surface
        };

        Fields = new TableLayoutPanel
        {
            Dock = DockStyle.Top,
            AutoSize = true,
            AutoSizeMode = AutoSizeMode.GrowAndShrink,
            ColumnCount = 1
        };
        Fields.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));

        (_errorPanel, _errorLabel) = UiHelper.CreateErrorBanner();
        body.Controls.Add(Fields);

        // ----- Footer ---------------------------------------------------------
        var footer = new Panel
        {
            Dock = DockStyle.Bottom,
            Height = 56,
            BackColor = AppTheme.SurfaceAlt,
            Padding = new Padding(20, 11, 20, 11)
        };
        var footerBorder = new Panel { Dock = DockStyle.Top, Height = 1, BackColor = AppTheme.Border };

        _btnCancel = UiHelper.CreateSecondaryButton(readOnly ? "Close" : "Cancel", 94, 34);
        _btnCancel.Dock = DockStyle.Right;
        _btnCancel.Margin = Padding.Empty;
        _btnCancel.Click += (_, _) =>
        {
            DialogResult = DialogResult.Cancel;
            Close();
        };

        _btnPrimary = UiHelper.CreatePrimaryButton(primaryButtonText, 126, 34);
        _btnPrimary.Dock = DockStyle.Right;
        _btnPrimary.Visible = !readOnly;
        _btnPrimary.Click += async (_, _) => await HandleSubmitAsync();

        var spacer = new Panel { Dock = DockStyle.Right, Width = 8, Visible = !readOnly };

        footer.Controls.Add(_btnPrimary);
        footer.Controls.Add(spacer);
        footer.Controls.Add(_btnCancel);
        footer.Controls.Add(footerBorder);

        Controls.Add(body);
        Controls.Add(header);
        Controls.Add(footer);

        CancelButton = _btnCancel;
        if (!readOnly)
        {
            AcceptButton = _btnPrimary;
        }
    }

    protected void AddField(string labelText, Control control)
    {
        var row = Fields.RowCount++;
        Fields.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        Fields.Controls.Add(UiHelper.CreateFieldLabel(labelText), 0, row);

        var ctrlRow = Fields.RowCount++;
        Fields.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        Fields.Controls.Add(control, 0, ctrlRow);
    }

    protected void AddControlRow(Control control)
    {
        var row = Fields.RowCount++;
        Fields.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        Fields.Controls.Add(control, 0, row);
    }

    protected void FinalizeLayout(int maxHeight = 660)
    {
        AddControlRow(_errorPanel);
        UpdateDialogHeight(maxHeight);
    }

    protected void UpdateDialogHeight(int maxHeight = 660)
    {
        Fields.PerformLayout();
        var desiredHeight = 50 + 56 + Fields.PreferredSize.Height + 34;
        var clamped = Math.Clamp(desiredHeight, 240, maxHeight);
        ClientSize = new Size(ClientSize.Width, clamped);
    }

    protected void ShowValidationError(string message)
    {
        UiHelper.SetErrorBanner(_errorPanel, _errorLabel, message);
        UpdateDialogHeight();
    }

    protected void ClearValidationError()
    {
        if (_errorPanel.Visible)
        {
            UiHelper.SetErrorBanner(_errorPanel, _errorLabel, string.Empty);
        }
    }

    private async Task HandleSubmitAsync()
    {
        if (_readOnly) return;
        ClearValidationError();

        await UiHelper.RunBusyAsync(this, async () =>
        {
            try
            {
                if (await OnSubmitAsync())
                {
                    DialogResult = DialogResult.OK;
                    Close();
                }
            }
            catch (Exception ex)
            {
                UiHelper.ShowUnexpectedError(this, $"UI ({GetType().Name})", ex);
            }
        }, _btnPrimary, _btnCancel);
    }

    /// <summary>
    /// Validates and persists changes. Return <c>true</c> to close the modal with
    /// <see cref="DialogResult.OK"/>, or <c>false</c> to remain open.
    /// </summary>
    protected virtual Task<bool> OnSubmitAsync() => Task.FromResult(true);
}
