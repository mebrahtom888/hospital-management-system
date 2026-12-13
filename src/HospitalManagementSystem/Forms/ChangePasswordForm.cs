using HospitalManagementSystem.Services;
using HospitalManagementSystem.Utilities;

namespace HospitalManagementSystem.Forms;

/// <summary>
/// Small dialog letting the signed-in user change their own password
/// (available to both Admin and Staff). All rules live in
/// <see cref="IUserService.ChangeOwnPasswordAsync"/>.
/// </summary>
public class ChangePasswordForm : Form
{
    private readonly IUserService _service;

    private readonly TextBox _txtCurrent = new();
    private readonly TextBox _txtNew = new();
    private readonly TextBox _txtConfirm = new();
    private readonly Label _lblError = new();

    public ChangePasswordForm(IUserService service)
    {
        _service = service;
        BuildUi();
    }

    private void BuildUi()
    {
        Text = "Change Password";
        Size = new Size(460, 340);
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        MinimizeBox = false;
        StartPosition = FormStartPosition.CenterParent;
        BackColor = AppTheme.Background;
        Font = new Font("Segoe UI", 9.5F);

        var lblTitle = new Label
        {
            Text = "Change your password",
            Font = new Font("Segoe UI", 13F, FontStyle.Bold),
            ForeColor = AppTheme.TextDark,
            AutoSize = true,
            Location = new Point(22, 18)
        };

        var lblWho = new Label
        {
            Text = $"Signed in as {SessionManager.DisplayName}",
            Font = new Font("Segoe UI", 9F),
            ForeColor = AppTheme.TextMuted,
            AutoSize = true,
            Location = new Point(24, 46)
        };

        _txtCurrent.Location = new Point(24, 92);
        _txtCurrent.Size = new Size(394, 27);
        _txtCurrent.UseSystemPasswordChar = true;
        _txtCurrent.PlaceholderText = "Current password";

        _txtNew.Location = new Point(24, 134);
        _txtNew.Size = new Size(394, 27);
        _txtNew.UseSystemPasswordChar = true;
        _txtNew.PlaceholderText = "New password (8+ chars, letter + digit)";

        _txtConfirm.Location = new Point(24, 176);
        _txtConfirm.Size = new Size(394, 27);
        _txtConfirm.UseSystemPasswordChar = true;
        _txtConfirm.PlaceholderText = "Confirm new password";

        _lblError.Location = new Point(24, 214);
        _lblError.Size = new Size(394, 46);
        _lblError.ForeColor = AppTheme.Danger;
        _lblError.Font = new Font("Segoe UI", 9F);

        var btnSave = new Button
        {
            Text = "Change Password",
            Location = new Point(24, 264),
            Size = new Size(160, 36),
            FlatStyle = FlatStyle.Flat,
            BackColor = AppTheme.Primary,
            ForeColor = Color.White,
            Cursor = Cursors.Hand,
            Font = new Font("Segoe UI", 9.5F, FontStyle.Bold)
        };
        btnSave.Click += async (_, _) => await SaveAsync();

        var btnCancel = new Button
        {
            Text = "Cancel",
            Location = new Point(196, 264),
            Size = new Size(100, 36),
            FlatStyle = FlatStyle.Flat,
            BackColor = AppTheme.Surface,
            ForeColor = AppTheme.TextDark,
            Cursor = Cursors.Hand
        };
        btnCancel.FlatAppearance.BorderColor = AppTheme.Border;
        btnCancel.Click += (_, _) => Close();

        Controls.Add(lblTitle);
        Controls.Add(lblWho);
        Controls.Add(_txtCurrent);
        Controls.Add(_txtNew);
        Controls.Add(_txtConfirm);
        Controls.Add(_lblError);
        Controls.Add(btnSave);
        Controls.Add(btnCancel);

        AcceptButton = btnSave;
        CancelButton = btnCancel;
    }

    private async Task SaveAsync()
    {
        _lblError.Text = string.Empty;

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
            AppLogger.LogError("UI (ChangePasswordForm)", ex);
            MessageBox.Show(this, $"Unexpected error:\n\n{ex.Message}", "Error",
                MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }
}
