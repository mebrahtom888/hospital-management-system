using HospitalManagementSystem.Services;
using HospitalManagementSystem.Ui;
using HospitalManagementSystem.Utilities;

namespace HospitalManagementSystem.Forms.Modals;

/// <summary>
/// Modal dialog allowing an administrator to reset a user's password.
/// </summary>
public sealed class ResetPasswordModalForm : BaseModalForm
{
    private readonly IUserService _service;
    private readonly UserListItem _user;

    private readonly TextBox _txtPassword = UiHelper.CreateTextBox(100, placeholder: "8+ chars, letter + digit");
    private readonly TextBox _txtConfirm = UiHelper.CreateTextBox(100, placeholder: "Repeat new password");
    private readonly CheckBox _chkShow = new();

    public ResetPasswordModalForm(IUserService service, UserListItem user)
        : base($"Reset Password — {user.Username}", "Reset Password", width: 420)
    {
        _service = service;
        _user = user;

        _txtPassword.UseSystemPasswordChar = true;
        _txtConfirm.UseSystemPasswordChar = true;

        _chkShow.Text = "Show passwords";
        _chkShow.AutoSize = true;
        _chkShow.Font = UiHelper.SmallFont;
        _chkShow.ForeColor = AppTheme.TextMuted;
        _chkShow.Margin = new Padding(0, 4, 0, 2);
        _chkShow.CheckedChanged += (_, _) =>
        {
            var hide = !_chkShow.Checked;
            _txtPassword.UseSystemPasswordChar = hide;
            _txtConfirm.UseSystemPasswordChar = hide;
        };

        AddField("New Password *", _txtPassword);
        AddField("Confirm Password *", _txtConfirm);
        AddControlRow(_chkShow);

        FinalizeLayout();
    }

    protected override async Task<bool> OnSubmitAsync()
    {
        var result = await _service.ResetPasswordAsync(_user.UserId, _txtPassword.Text, _txtConfirm.Text);
        if (!result.Success)
        {
            ShowValidationError(result.ErrorMessage);
            return false;
        }

        return true;
    }
}
