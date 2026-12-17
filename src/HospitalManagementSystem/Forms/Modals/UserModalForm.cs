using HospitalManagementSystem.Models;
using HospitalManagementSystem.Services;
using HospitalManagementSystem.Ui;
using HospitalManagementSystem.Utilities;

namespace HospitalManagementSystem.Forms.Modals;

/// <summary>
/// Modal dialog for creating or editing a user account.
/// </summary>
public sealed class UserModalForm : BaseModalForm
{
    private readonly IUserService _service;
    private readonly UserListItem? _existing;

    private readonly TextBox _txtUsername = UiHelper.CreateTextBox(50, placeholder: "Letters, digits or underscore");
    private readonly TextBox _txtFullName = UiHelper.CreateTextBox(100, placeholder: "Full name");
    private readonly ComboBox _cboRole = UiHelper.CreateComboBox();
    private readonly CheckBox _chkActive = new();
    private readonly TextBox _txtPassword = UiHelper.CreateTextBox(100, placeholder: "8+ chars, letter + digit");
    private readonly TextBox _txtConfirm = UiHelper.CreateTextBox(100, placeholder: "Repeat password");
    private readonly CheckBox _chkShowPassword = new();

    public UserModalForm(IUserService service, UserListItem? existing = null)
        : base(existing is null ? "Add User" : $"Edit User — {existing.Username}", "Save")
    {
        _service = service;
        _existing = existing;

        _cboRole.Items.AddRange([User.RoleAdmin, User.RoleStaff]);
        _chkActive.AutoSize = true;
        _chkActive.Text = "Account active (can log in)";
        _chkActive.Checked = true;
        _chkActive.Margin = new Padding(0, 8, 0, 2);

        AddField("Username *", _txtUsername);
        AddField("Full Name *", _txtFullName);
        AddField("Role *", _cboRole);
        AddControlRow(_chkActive);

        if (existing is null)
        {
            _cboRole.SelectedIndex = 1;
            _txtPassword.UseSystemPasswordChar = true;
            _txtConfirm.UseSystemPasswordChar = true;

            _chkShowPassword.Text = "Show passwords";
            _chkShowPassword.AutoSize = true;
            _chkShowPassword.Font = UiHelper.SmallFont;
            _chkShowPassword.ForeColor = AppTheme.TextMuted;
            _chkShowPassword.Margin = new Padding(0, 4, 0, 2);
            _chkShowPassword.CheckedChanged += (_, _) =>
            {
                var hide = !_chkShowPassword.Checked;
                _txtPassword.UseSystemPasswordChar = hide;
                _txtConfirm.UseSystemPasswordChar = hide;
            };

            AddField("Password *", _txtPassword);
            AddField("Confirm Password *", _txtConfirm);
            AddControlRow(_chkShowPassword);
        }
        else
        {
            _txtUsername.Text = existing.Username;
            _txtUsername.ReadOnly = true;
            _txtUsername.BackColor = AppTheme.SurfaceAlt;
            _txtFullName.Text = existing.FullName;
            _cboRole.SelectedItem = existing.Role;
            _chkActive.Checked = existing.IsActive;

            var isSelf = SessionManager.CurrentUser?.UserId == existing.UserId;
            if (isSelf)
            {
                _cboRole.Enabled = false;
                _chkActive.Enabled = false;
                AddControlRow(new Label
                {
                    Text = "Own role and active status cannot be changed.",
                    AutoSize = true,
                    Font = UiHelper.SmallFont,
                    ForeColor = AppTheme.Warning,
                    Margin = new Padding(0, 4, 0, 2)
                });
            }
        }

        FinalizeLayout();
    }

    protected override async Task<bool> OnSubmitAsync()
    {
        if (_existing is null)
        {
            var user = new User
            {
                Username = _txtUsername.Text,
                FullName = _txtFullName.Text,
                Role = _cboRole.SelectedItem as string ?? User.RoleStaff,
                IsActive = _chkActive.Checked
            };

            var result = await _service.CreateAsync(user, _txtPassword.Text, _txtConfirm.Text);
            if (!result.Success)
            {
                ShowValidationError(result.ErrorMessage);
                return false;
            }
            return true;
        }
        else
        {
            var user = new User
            {
                UserId = _existing.UserId,
                Username = _existing.Username,
                FullName = _txtFullName.Text,
                Role = _cboRole.SelectedItem as string ?? User.RoleStaff,
                IsActive = _chkActive.Checked
            };

            var result = await _service.UpdateAsync(user);
            if (!result.Success)
            {
                ShowValidationError(result.ErrorMessage);
                return false;
            }
            return true;
        }
    }
}
