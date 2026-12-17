using HospitalManagementSystem.Services;
using HospitalManagementSystem.Ui;
using HospitalManagementSystem.Utilities;

namespace HospitalManagementSystem.Forms;

/// <summary>
/// Dialog letting the signed-in user change their own password
/// (available to both Admin and Staff).
/// </summary>
public class ChangePasswordForm : Form
{
    private readonly IUserService _service;

    private readonly TextBox _txtCurrent = new();
    private readonly TextBox _txtNew = new();
    private readonly TextBox _txtConfirm = new();
    private readonly CheckBox _chkShow = new();
    private readonly Label _lblError = new();
    private readonly Button _btnSave = UiHelper.CreatePrimaryButton("Change Password", 156, 36);
    private readonly Button _btnCancel = UiHelper.CreateSecondaryButton("Cancel", 100, 36);

    public ChangePasswordForm(IUserService service)
    {
        _service = service;
        BuildUi();
    }

    private void BuildUi()
    {
        Text = "Change Password";
        Size = new Size(460, 390);
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        MinimizeBox = false;
        StartPosition = FormStartPosition.CenterParent;
        BackColor = AppTheme.Background;
        Font = UiHelper.BodyFont;

        var lblTitle = new Label
        {
            Text = "Change your password",
            Font = new Font("Segoe UI", 13F, FontStyle.Bold),
            ForeColor = AppTheme.TextDark,
            AutoSize = true,
            Location = new Point(24, 18)
        };

        var lblWho = new Label
        {
            Text = $"Signed in as {SessionManager.DisplayName}",
            Font = UiHelper.SmallFont,
            ForeColor = AppTheme.TextMuted,
            AutoSize = true,
            Location = new Point(26, 46)
        };

        _txtCurrent.Location = new Point(24, 86);
        _txtCurrent.Size = new Size(394, 28);
        _txtCurrent.UseSystemPasswordChar = true;
        _txtCurrent.PlaceholderText = "Current password";

        _txtNew.Location = new Point(24, 128);
        _txtNew.Size = new Size(394, 28);
        _txtNew.UseSystemPasswordChar = true;
        _txtNew.PlaceholderText = "New password (8+ chars, letter + digit)";

        _txtConfirm.Location = new Point(24, 170);
        _txtConfirm.Size = new Size(394, 28);
        _txtConfirm.UseSystemPasswordChar = true;
        _txtConfirm.PlaceholderText = "Confirm new password";

        _chkShow.Text = "Show passwords";
        _chkShow.AutoSize = true;
        _chkShow.Location = new Point(26, 208);
        _chkShow.ForeColor = AppTheme.TextMuted;
        _chkShow.Font = UiHelper.SmallFont;
        _chkShow.CheckedChanged += (_, _) =>
        {
            var hide = !_chkShow.Checked;
            _txtCurrent.UseSystemPasswordChar = hide;
            _txtNew.UseSystemPasswordChar = hide;
            _txtConfirm.UseSystemPasswordChar = hide;
        };

        _lblError.Location = new Point(24, 238);
        _lblError.Size = new Size(394, 48);
        _lblError.ForeColor = AppTheme.Danger;
        _lblError.Font = UiHelper.SmallFont;

        _btnSave.Location = new Point(24, 296);
        _btnSave.Click += async (_, _) => await SaveAsync();

        _btnCancel.Location = new Point(192, 296);
        _btnCancel.Click += (_, _) => Close();

        Controls.AddRange([
            lblTitle, lblWho, _txtCurrent, _txtNew, _txtConfirm,
            _chkShow, _lblError, _btnSave, _btnCancel
        ]);

        AcceptButton = _btnSave;
        CancelButton = _btnCancel;
    }

    private async Task SaveAsync()
    {
        _lblError.Text = string.Empty;

        await UiHelper.RunBusyAsync(this, async () =>
        {
            try
            {
                var result = await _service.ChangeOwnPasswordAsync(
                    _txtCurrent.Text, _txtNew.Text, _txtConfirm.Text);

                if (!result.Success)
                {
                    _lblError.Text = result.ErrorMessage;
                    return;
                }

                MessageBox.Show(this, "Your password has been changed.", "Password Changed",
                    MessageBoxButtons.OK, MessageBoxIcon.Information);
                Close();
            }
            catch (Exception ex)
            {
                UiHelper.ShowUnexpectedError(this, "UI (ChangePasswordForm)", ex);
            }
        }, _btnSave, _btnCancel);
    }
}
