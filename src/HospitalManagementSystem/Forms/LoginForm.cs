using HospitalManagementSystem.Services;
using HospitalManagementSystem.Utilities;

namespace HospitalManagementSystem.Forms;

/// <summary>
/// Login screen: validates username/password through <see cref="IAuthService"/>,
/// shows field errors, and starts the user session on success.
/// </summary>
public class LoginForm : Form
{
    private readonly IAuthService _authService;

    private readonly Label _lblError = new();
    private readonly TextBox _txtUsername = new();
    private readonly TextBox _txtPassword = new();
    private readonly CheckBox _chkShowPassword = new();
    private readonly Button _btnLogin = new();
    private readonly Button _btnCancel = new();

    public LoginForm(IAuthService authService)
    {
        _authService = authService;
        BuildUi();
    }

    private void BuildUi()
    {
        Text = "Hospital Management System - Login";
        Size = new Size(430, 560);
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        MinimizeBox = false;
        StartPosition = FormStartPosition.CenterScreen;
        BackColor = AppTheme.Background;
        Font = new Font("Segoe UI", 10F);

        // ----- Header with logo placeholder -----------------------------------
        var header = new Panel
        {
            Dock = DockStyle.Top,
            Height = 150,
            BackColor = AppTheme.Primary
        };

        var lblLogo = new Label
        {
            Text = "HMS",
            Font = new Font("Segoe UI", 30F, FontStyle.Bold),
            ForeColor = Color.White,
            AutoSize = true,
            Location = new Point(30, 28)
        };

        var lblHospital = new Label
        {
            Text = AppConfig.HospitalName,
            Font = new Font("Segoe UI", 11F, FontStyle.Bold),
            ForeColor = Color.White,
            AutoSize = true,
            Location = new Point(32, 88)
        };

        var lblSubtitle = new Label
        {
            Text = "Hospital Management System",
            Font = new Font("Segoe UI", 9F),
            ForeColor = AppTheme.TextLight,
            AutoSize = true,
            Location = new Point(32, 114)
        };

        header.Controls.Add(lblLogo);
        header.Controls.Add(lblHospital);
        header.Controls.Add(lblSubtitle);

        // ----- Input fields ----------------------------------------------------
        var lblUsername = new Label
        {
            Text = "Username",
            AutoSize = true,
            Location = new Point(40, 180),
            ForeColor = AppTheme.TextDark
        };

        _txtUsername.Location = new Point(40, 206);
        _txtUsername.Size = new Size(350, 27);
        _txtUsername.MaxLength = 50;

        var lblPassword = new Label
        {
            Text = "Password",
            AutoSize = true,
            Location = new Point(40, 248),
            ForeColor = AppTheme.TextDark
        };

        _txtPassword.Location = new Point(40, 274);
        _txtPassword.Size = new Size(350, 27);
        _txtPassword.UseSystemPasswordChar = true;
        _txtPassword.MaxLength = 100;

        _chkShowPassword.Text = "Show password";
        _chkShowPassword.AutoSize = true;
        _chkShowPassword.Location = new Point(42, 310);
        _chkShowPassword.ForeColor = AppTheme.TextMuted;
        _chkShowPassword.CheckedChanged += (_, _) =>
            _txtPassword.UseSystemPasswordChar = !_chkShowPassword.Checked;

        // ----- Error message ---------------------------------------------------
        _lblError.AutoSize = false;
        _lblError.Location = new Point(40, 344);
        _lblError.Size = new Size(350, 44);
        _lblError.ForeColor = AppTheme.Danger;
        _lblError.Font = new Font("Segoe UI", 9F);

        // ----- Buttons ---------------------------------------------------------
        _btnLogin.Text = "Login";
        _btnLogin.Location = new Point(40, 400);
        _btnLogin.Size = new Size(170, 44);
        _btnLogin.FlatStyle = FlatStyle.Flat;
        _btnLogin.FlatAppearance.BorderSize = 0;
        _btnLogin.BackColor = AppTheme.Primary;
        _btnLogin.ForeColor = Color.White;
        _btnLogin.Font = new Font("Segoe UI", 10F, FontStyle.Bold);
        _btnLogin.Cursor = Cursors.Hand;
        _btnLogin.Click += BtnLogin_Click;

        _btnCancel.Text = "Cancel";
        _btnCancel.Location = new Point(220, 400);
        _btnCancel.Size = new Size(170, 44);
        _btnCancel.FlatStyle = FlatStyle.Flat;
        _btnCancel.FlatAppearance.BorderColor = AppTheme.Border;
        _btnCancel.BackColor = AppTheme.Surface;
        _btnCancel.ForeColor = AppTheme.TextDark;
        _btnCancel.Cursor = Cursors.Hand;
        _btnCancel.Click += (_, _) =>
        {
            DialogResult = DialogResult.Cancel;
            Close();
        };

        var lblHint = new Label
        {
            Text = AppConfig.ShowDemoHint
                ? "Demo account: admin / Admin@123"
                : "Sign in with your assigned staff or administrator credentials.",
            AutoSize = true,
            Location = new Point(40, 460),
            ForeColor = AppTheme.TextMuted,
            Font = new Font("Segoe UI", 8.5F)
        };

        Controls.Add(header);
        Controls.Add(lblUsername);
        Controls.Add(_txtUsername);
        Controls.Add(lblPassword);
        Controls.Add(_txtPassword);
        Controls.Add(_chkShowPassword);
        Controls.Add(_lblError);
        Controls.Add(_btnLogin);
        Controls.Add(_btnCancel);
        Controls.Add(lblHint);

        AcceptButton = _btnLogin;
        CancelButton = _btnCancel;

        _txtUsername.Focus();
    }

    private async void BtnLogin_Click(object? sender, EventArgs e)
    {
        ShowError(string.Empty);

        if (string.IsNullOrWhiteSpace(_txtUsername.Text) || string.IsNullOrWhiteSpace(_txtPassword.Text))
        {
            ShowError("Please enter both username and password.");
            return;
        }

        _btnLogin.Enabled = false;
        _btnCancel.Enabled = false;
        UseWaitCursor = true;

        try
        {
            var result = await _authService.LoginAsync(_txtUsername.Text, _txtPassword.Text);

            if (!result.Success)
            {
                ShowError(result.ErrorMessage);
                _txtPassword.SelectAll();
                _txtPassword.Focus();
                return;
            }

            SessionManager.Start(result.Data!);
            DialogResult = DialogResult.OK;
            Close();
        }
        catch (Exception ex)
        {
            ShowError($"Login failed: {ex.Message}");
        }
        finally
        {
            _btnLogin.Enabled = true;
            _btnCancel.Enabled = true;
            UseWaitCursor = false;
        }
    }

    private void ShowError(string message)
    {
        _lblError.Text = message;
    }
}
