using HospitalManagementSystem.Services;
using HospitalManagementSystem.Utilities;
using System.Runtime.InteropServices;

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

    private Panel _card = null!;
    private Panel _brandPanel = null!;

    public LoginForm(IAuthService authService)
    {
        _authService = authService;
        BuildUi();
    }

    private void BuildUi()
    {
        Text = "Hospital Management System - Login";
        Size = new Size(960, 640);
        MinimumSize = new Size(780, 580);
        StartPosition = FormStartPosition.CenterScreen;
        BackColor = AppTheme.Background;
        Font = new Font("Segoe UI", 10F);

        // ---- Borderless rounded shell ----
        FormBorderStyle = FormBorderStyle.None;
        DoubleBuffered = true;
        Padding = new Padding(1);

        void ApplyRoundedRegion()
        {
            const int radius = 14;
            using var path = new System.Drawing.Drawing2D.GraphicsPath();
            var r = new Rectangle(0, 0, Width - 1, Height - 1);
            int d = radius * 2;
            path.AddArc(r.X, r.Y, d, d, 180, 90);
            path.AddArc(r.Right - d, r.Y, d, d, 270, 90);
            path.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90);
            path.AddArc(r.X, r.Bottom - d, d, d, 90, 90);
            path.CloseFigure();
            Region = new Region(path);
        }
        ApplyRoundedRegion();
        Resize += (_, _) => ApplyRoundedRegion();

        // ---- Custom title bar ----
        var titleBar = new Panel
        {
            Dock = DockStyle.Top,
            Height = 42,
            BackColor = AppTheme.Primary
        };
        titleBar.MouseDown += titleBar_MouseDown;
        titleBar.MouseDoubleClick += (_, _) => ToggleMaximize();

        var lblTitle = new Label
        {
            Text = "Hospital Management System",
            Font = new Font("Segoe UI", 9.5F, FontStyle.Bold),
            ForeColor = Color.White,
            AutoSize = true,
            Location = new Point(16, 10)
        };
        lblTitle.MouseDown += titleBar_MouseDown;

        var btnMin = CreateWindowButton("—");
        btnMin.Anchor = AnchorStyles.Top | AnchorStyles.Right;
        btnMin.Click += (_, _) => WindowState = FormWindowState.Minimized;

        var btnMax = CreateWindowButton("□");
        btnMax.Anchor = AnchorStyles.Top | AnchorStyles.Right;
        btnMax.Click += (_, _) => ToggleMaximize();

        var btnClose = CreateWindowButton("✕");
        btnClose.Anchor = AnchorStyles.Top | AnchorStyles.Right;
        btnClose.Click += (_, _) =>
        {
            DialogResult = DialogResult.Cancel;
            Close();
        };

        titleBar.SizeChanged += (_, _) =>
        {
            btnClose.Location = new Point(titleBar.Width - 44, 0);
            btnMax.Location = new Point(titleBar.Width - 88, 0);
            btnMin.Location = new Point(titleBar.Width - 132, 0);
        };

        titleBar.Controls.Add(lblTitle);
        titleBar.Controls.Add(btnMin);
        titleBar.Controls.Add(btnMax);
        titleBar.Controls.Add(btnClose);

        // ---- Body ----
        var body = new Panel
        {
            Dock = DockStyle.Fill,
            BackColor = AppTheme.Background
        };

        // ---- Left branding panel ----
        _brandPanel = new Panel
        {
            Dock = DockStyle.Left,
            Width = 440,
            BackColor = AppTheme.PrimaryDark
        };

        // Branding container keeps all brand text properly spaced
        var brandContent = new Panel
        {
            Dock = DockStyle.Fill,
            Padding = new Padding(40, 0, 32, 0)
        };

        var lblLogo = new Label
        {
            Text = "HMS",
            Font = new Font("Segoe UI", 48F, FontStyle.Bold),
            ForeColor = Color.White,
            AutoSize = true,
            Location = new Point(40, 120)
        };

        var lblHospital = new Label
        {
            Text = AppConfig.HospitalName,
            Font = new Font("Segoe UI", 15F, FontStyle.Bold),
            ForeColor = Color.White,
            AutoSize = false,
            Size = new Size(360, 56),
            Location = new Point(42, 218)
        };

        // Dedicated visible system title (not hidden behind card)
        var lblSystemName = new Label
        {
            Text = "Hospital Management System",
            Font = new Font("Segoe UI", 13F, FontStyle.Bold),
            ForeColor = Color.FromArgb(180, 220, 255),
            AutoSize = false,
            Size = new Size(360, 36),
            Location = new Point(42, 282)
        };

        var lblSubtitle = new Label
        {
            Text = "A secure, paperless system for patients, doctors,\r\nappointments, admissions, billing, and reports.",
            Font = new Font("Segoe UI", 10F),
            ForeColor = AppTheme.TextLight,
            AutoSize = false,
            Size = new Size(360, 70),
            Location = new Point(42, 328)
        };

        brandContent.Controls.Add(lblLogo);
        brandContent.Controls.Add(lblHospital);
        brandContent.Controls.Add(lblSystemName);
        brandContent.Controls.Add(lblSubtitle);
        _brandPanel.Controls.Add(brandContent);

        // ---- Right login area ----
        var rightArea = new Panel
        {
            Dock = DockStyle.Fill,
            BackColor = AppTheme.Background
        };

        _card = new Panel
        {
            Size = new Size(400, 390),
            BackColor = AppTheme.Surface,
            Padding = new Padding(20)
        };
        _card.Paint += (_, e) =>
        {
            using var pen = new Pen(AppTheme.Border);
            e.Graphics.DrawRectangle(pen, 0, 0, _card.Width - 1, _card.Height - 1);
        };

        var lblWelcome = new Label
        {
            Text = "Welcome back",
            Font = new Font("Segoe UI", 16F, FontStyle.Bold),
            ForeColor = AppTheme.TextDark,
            AutoSize = true,
            Location = new Point(24, 22)
        };

        var lblSignIn = new Label
        {
            Text = "Sign in to your account",
            Font = new Font("Segoe UI", 9.5F),
            ForeColor = AppTheme.TextMuted,
            AutoSize = true,
            Location = new Point(26, 56)
        };

        var lblUsername = new Label
        {
            Text = "Username",
            Font = new Font("Segoe UI", 9.5F, FontStyle.Bold),
            AutoSize = true,
            Location = new Point(24, 92),
            ForeColor = AppTheme.TextDark
        };

        _txtUsername.Location = new Point(24, 118);
        _txtUsername.Size = new Size(352, 30);
        _txtUsername.MaxLength = 50;
        _txtUsername.Font = new Font("Segoe UI", 10.5F);
        _txtUsername.BorderStyle = BorderStyle.FixedSingle;

        var lblPassword = new Label
        {
            Text = "Password",
            Font = new Font("Segoe UI", 9.5F, FontStyle.Bold),
            AutoSize = true,
            Location = new Point(24, 162),
            ForeColor = AppTheme.TextDark
        };

        _txtPassword.Location = new Point(24, 188);
        _txtPassword.Size = new Size(352, 30);
        _txtPassword.UseSystemPasswordChar = true;
        _txtPassword.MaxLength = 100;
        _txtPassword.Font = new Font("Segoe UI", 10.5F);
        _txtPassword.BorderStyle = BorderStyle.FixedSingle;

        _chkShowPassword.Text = "Show password";
        _chkShowPassword.AutoSize = true;
        _chkShowPassword.Location = new Point(26, 226);
        _chkShowPassword.ForeColor = AppTheme.TextMuted;
        _chkShowPassword.Font = new Font("Segoe UI", 9F);
        _chkShowPassword.CheckedChanged += (_, _) =>
            _txtPassword.UseSystemPasswordChar = !_chkShowPassword.Checked;

        _lblError.AutoSize = false;
        _lblError.Location = new Point(24, 254);
        _lblError.Size = new Size(352, 40);
        _lblError.ForeColor = AppTheme.Danger;
        _lblError.Font = new Font("Segoe UI", 9F);

        _btnLogin.Text = "Login";
        _btnLogin.Location = new Point(24, 300);
        _btnLogin.Size = new Size(170, 44);
        _btnLogin.FlatStyle = FlatStyle.Flat;
        _btnLogin.FlatAppearance.BorderSize = 0;
        _btnLogin.BackColor = AppTheme.Primary;
        _btnLogin.ForeColor = Color.White;
        _btnLogin.Font = new Font("Segoe UI", 10F, FontStyle.Bold);
        _btnLogin.Cursor = Cursors.Hand;
        _btnLogin.Click += BtnLogin_Click;

        _btnCancel.Text = "Cancel";
        _btnCancel.Location = new Point(206, 300);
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
            Text = "Default account: admin / Admin@123",
            AutoSize = true,
            Location = new Point(24, 356),
            ForeColor = AppTheme.TextMuted,
            Font = new Font("Segoe UI", 8.5F)
        };

        _card.Controls.Add(lblWelcome);
        _card.Controls.Add(lblSignIn);
        _card.Controls.Add(lblUsername);
        _card.Controls.Add(_txtUsername);
        _card.Controls.Add(lblPassword);
        _card.Controls.Add(_txtPassword);
        _card.Controls.Add(_chkShowPassword);
        _card.Controls.Add(_lblError);
        _card.Controls.Add(_btnLogin);
        _card.Controls.Add(_btnCancel);
        _card.Controls.Add(lblHint);

        rightArea.Controls.Add(_card);

        void LayoutResponsive()
        {
            int desiredBrand = Math.Clamp((int)(body.ClientSize.Width * 0.45), 360, 480);
            _brandPanel.Width = desiredBrand;

            // Keep brand text inside panel even if user shrinks window
            lblHospital.MaximumSize = new Size(desiredBrand - 80, 0);
            lblSystemName.MaximumSize = new Size(desiredBrand - 80, 0);
            lblSubtitle.MaximumSize = new Size(desiredBrand - 80, 0);

            int x = (rightArea.ClientSize.Width - _card.Width) / 2;
            int y = (rightArea.ClientSize.Height - _card.Height) / 2;
            _card.Location = new Point(Math.Max(16, x), Math.Max(16, y));
        }

        body.Resize += (_, _) => LayoutResponsive();
        rightArea.Resize += (_, _) => LayoutResponsive();

        body.Controls.Add(rightArea);
        body.Controls.Add(_brandPanel);

        Controls.Add(body);
        Controls.Add(titleBar);

        Shown += (_, _) => LayoutResponsive();

        AcceptButton = _btnLogin;
        CancelButton = _btnCancel;

        _txtUsername.Focus();
    }

    private void ToggleMaximize()
    {
        WindowState = WindowState == FormWindowState.Maximized
            ? FormWindowState.Normal
            : FormWindowState.Maximized;
    }

    private void titleBar_MouseDown(object? sender, MouseEventArgs e)
    {
        if (e.Button == MouseButtons.Left && WindowState != FormWindowState.Maximized)
        {
            ReleaseCapture();
            SendMessage(Handle, 0xA1, 0x2, 0);
        }
    }

    [DllImport("user32.dll")]
    private static extern bool ReleaseCapture();

    [DllImport("user32.dll")]
    private static extern int SendMessage(IntPtr hWnd, int msg, int wParam, int lParam);

    private static Button CreateWindowButton(string glyph)
    {
        var b = new Button
        {
            Text = glyph,
            Size = new Size(44, 42),
            FlatStyle = FlatStyle.Flat,
            BackColor = Color.Transparent,
            ForeColor = Color.White,
            Font = new Font("Segoe UI", 11F),
            TabStop = false,
            Cursor = Cursors.Hand
        };
        b.FlatAppearance.BorderSize = 0;
        b.FlatAppearance.MouseOverBackColor = Color.FromArgb(30, 255, 255, 255);
        return b;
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