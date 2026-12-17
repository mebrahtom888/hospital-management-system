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
        Size = new Size(1000, 680);
        MinimumSize = new Size(820, 600);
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

        // ---- Left branding panel (spacious, extra gap under HMS) ----
        _brandPanel = new Panel
        {
            Dock = DockStyle.Left,
            Width = 480,
            BackColor = AppTheme.PrimaryDark
        };

        var lblLogo = new Label
        {
            Text = "HMS",
            Font = new Font("Segoe UI", 50F, FontStyle.Bold),
            ForeColor = Color.White,
            AutoSize = true,
            Location = new Point(44, 76)
        };

        // Big vertical gap between HMS and the text below it
        var lblHospital = new Label
        {
            Text = AppConfig.HospitalName,
            Font = new Font("Segoe UI", 15F, FontStyle.Bold),
            ForeColor = Color.White,
            AutoSize = false,
            Size = new Size(390, 60),
            Location = new Point(46, 230)
        };

        var lblSystemName = new Label
        {
            Text = "Hospital Management System",
            Font = new Font("Segoe UI", 13F, FontStyle.Bold),
            ForeColor = Color.FromArgb(180, 220, 255),
            AutoSize = false,
            Size = new Size(390, 36),
            Location = new Point(46, 302)
        };

        var lblTagline = new Label
        {
            Text = "One place for patients, doctors, appointments,\r\nadmissions, billing and reports.",
            Font = new Font("Segoe UI", 10F),
            ForeColor = AppTheme.TextLight,
            AutoSize = false,
            Size = new Size(390, 54),
            Location = new Point(46, 352)
        };

        var lblFeatures = new Label
        {
            Text = "•  Register and manage patients\n•  Schedule and track appointments\n•  Record admissions, rooms and discharges\n•  Manage billing, payments and balances\n•  Generate reports and summaries",
            Font = new Font("Segoe UI", 9.5F),
            ForeColor = Color.FromArgb(215, 225, 240),
            AutoSize = false,
            Size = new Size(390, 150),
            Location = new Point(46, 430)
        };

        _brandPanel.Controls.Add(lblLogo);
        _brandPanel.Controls.Add(lblHospital);
        _brandPanel.Controls.Add(lblSystemName);
        _brandPanel.Controls.Add(lblTagline);
        _brandPanel.Controls.Add(lblFeatures);

        // ---- Right login area ----
        var rightArea = new Panel
        {
            Dock = DockStyle.Fill,
            BackColor = AppTheme.Background
        };

        _card = new Panel
        {
            Size = new Size(410, 400),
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
            Location = new Point(24, 94),
            ForeColor = AppTheme.TextDark
        };

        _txtUsername.Location = new Point(24, 120);
        _txtUsername.Size = new Size(360, 30);
        _txtUsername.MaxLength = 50;
        _txtUsername.Font = new Font("Segoe UI", 10.5F);
        _txtUsername.BorderStyle = BorderStyle.FixedSingle;

        var lblPassword = new Label
        {
            Text = "Password",
            Font = new Font("Segoe UI", 9.5F, FontStyle.Bold),
            AutoSize = true,
            Location = new Point(24, 166),
            ForeColor = AppTheme.TextDark
        };

        _txtPassword.Location = new Point(24, 192);
        _txtPassword.Size = new Size(360, 30);
        _txtPassword.UseSystemPasswordChar = true;
        _txtPassword.MaxLength = 100;
        _txtPassword.Font = new Font("Segoe UI", 10.5F);
        _txtPassword.BorderStyle = BorderStyle.FixedSingle;

        _chkShowPassword.Text = "Show password";
        _chkShowPassword.AutoSize = true;
        _chkShowPassword.Location = new Point(26, 232);
        _chkShowPassword.ForeColor = AppTheme.TextMuted;
        _chkShowPassword.Font = new Font("Segoe UI", 9F);
        _chkShowPassword.CheckedChanged += (_, _) =>
            _txtPassword.UseSystemPasswordChar = !_chkShowPassword.Checked;

        _lblError.AutoSize = false;
        _lblError.Location = new Point(24, 262);
        _lblError.Size = new Size(360, 40);
        _lblError.ForeColor = AppTheme.Danger;
        _lblError.Font = new Font("Segoe UI", 9F);

        _btnLogin.Text = "Login";
        _btnLogin.Location = new Point(24, 310);
        _btnLogin.Size = new Size(174, 44);
        _btnLogin.FlatStyle = FlatStyle.Flat;
        _btnLogin.FlatAppearance.BorderSize = 0;
        _btnLogin.BackColor = AppTheme.Primary;
        _btnLogin.ForeColor = Color.White;
        _btnLogin.Font = new Font("Segoe UI", 10F, FontStyle.Bold);
        _btnLogin.Cursor = Cursors.Hand;
        _btnLogin.Click += BtnLogin_Click;

        _btnCancel.Text = "Cancel";
        _btnCancel.Location = new Point(210, 310);
        _btnCancel.Size = new Size(174, 44);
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
            Location = new Point(24, 366),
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
            int desiredBrand = Math.Clamp((int)(body.ClientSize.Width * 0.48), 400, 520);
            _brandPanel.Width = desiredBrand;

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