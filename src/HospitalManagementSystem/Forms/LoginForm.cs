using HospitalManagementSystem.Services;
using HospitalManagementSystem.Utilities;
using System.IO;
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
    private Panel _body = null!;
    private Image? _backgroundImage;

    public LoginForm(IAuthService authService)
    {
        _authService = authService;
        BuildUi();
    }

    private void BuildUi()
    {
        Text = "HOSPITAL MANAGEMENT SYSTEM - Login";
        Size = new Size(1000, 700);
        MinimumSize = new Size(820, 620);
        StartPosition = FormStartPosition.CenterScreen;
        BackColor = AppTheme.PrimaryDark;
        Font = new Font("Segoe UI", 10F);

        // ---- Borderless rounded shell ----
        FormBorderStyle = FormBorderStyle.None;
        DoubleBuffered = true;
        Padding = new Padding(1);
        SetStyle(ControlStyles.OptimizedDoubleBuffer |
                 ControlStyles.AllPaintingInWmPaint |
                 ControlStyles.UserPaint, true);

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

        // ---- Load background image once ----
        var imagePath = Path.Combine(AppContext.BaseDirectory, "Resources", "login_bg.jpg");
        if (File.Exists(imagePath))
        {
            _backgroundImage = Image.FromFile(imagePath);
        }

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
            Text = "HOSPITAL MANAGEMENT SYSTEM",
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

        // ---- Body paints image + light overlay once ----
        _body = new Panel
        {
            Dock = DockStyle.Fill,
            BackColor = AppTheme.PrimaryDark
        };
        _body.GetType().GetProperty("DoubleBuffered",
            System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic)
            ?.SetValue(_body, true);

        _body.Paint += (_, e) =>
        {
            var g = e.Graphics;
            if (_backgroundImage is not null)
            {
                g.DrawImage(_backgroundImage, 0, 0, _body.Width, _body.Height);
            }
            // Light overlay only (image remains clearly visible)
            using var overlayBrush = new SolidBrush(Color.FromArgb(95, 8, 24, 52));
            g.FillRectangle(overlayBrush, _body.ClientRectangle);
        };

        // ---- Left branding panel: painted semi-transparent, image shows through ----
        _brandPanel = new Panel
        {
            Dock = DockStyle.Left,
            Width = 480,
            BackColor = AppTheme.PrimaryDark
        };
        _brandPanel.GetType().GetProperty("DoubleBuffered",
            System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic)
            ?.SetValue(_brandPanel, true);
        _brandPanel.Paint += (_, e) =>
        {
            using var brush = new SolidBrush(Color.FromArgb(150, 10, 26, 58));
            e.Graphics.FillRectangle(brush, _brandPanel.ClientRectangle);
        };

        var lblLogo = new Label
        {
            Text = "HMS",
            Font = new Font("Segoe UI", 50F, FontStyle.Bold),
            ForeColor = Color.FromArgb(120, 235, 255),
            BackColor = Color.Transparent,
            AutoSize = true,
            Location = new Point(44, 76)
        };

        var lblHospital = new Label
        {
            Text = "HOSPITAL MANAGEMENT SYSTEM",
            Font = new Font("Segoe UI", 13F, FontStyle.Bold),
            ForeColor = Color.White,
            BackColor = Color.Transparent,
            AutoSize = false,
            Size = new Size(390, 56),
            Location = new Point(46, 230)
        };

        var lblTagline = new Label
        {
            Text = "One place for patients, doctors, appointments,\r\nadmissions, billing and reports.",
            Font = new Font("Segoe UI", 10F),
            ForeColor = Color.FromArgb(230, 240, 255),
            BackColor = Color.Transparent,
            AutoSize = false,
            Size = new Size(390, 54),
            Location = new Point(46, 296)
        };

        var lblFeatures = new Label
        {
            Text = "•  Register and manage patients\n•  Schedule and track appointments\n•  Record admissions, rooms and discharges\n•  Manage billing, payments and balances\n•  Generate reports and summaries",
            Font = new Font("Segoe UI", 9.5F),
            ForeColor = Color.FromArgb(215, 230, 250),
            BackColor = Color.Transparent,
            AutoSize = false,
            Size = new Size(390, 150),
            Location = new Point(46, 370)
        };

        _brandPanel.Controls.Add(lblLogo);
        _brandPanel.Controls.Add(lblHospital);
        _brandPanel.Controls.Add(lblTagline);
        _brandPanel.Controls.Add(lblFeatures);

        // ---- Right login area: semi-transparent, image shows through ----
        var rightArea = new Panel
        {
            Dock = DockStyle.Fill,
            BackColor = AppTheme.PrimaryDark
        };
        rightArea.GetType().GetProperty("DoubleBuffered",
            System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic)
            ?.SetValue(rightArea, true);
        rightArea.Paint += (_, e) =>
        {
            using var brush = new SolidBrush(Color.FromArgb(70, 8, 24, 52));
            e.Graphics.FillRectangle(brush, rightArea.ClientRectangle);
        };

        _card = new Panel
        {
            Size = new Size(420, 460),
            BackColor = Color.FromArgb(240, 250, 252, 255), // light frosted card
            Padding = new Padding(20)
        };
        _card.Paint += (_, e) =>
        {
            using var pen = new Pen(Color.FromArgb(120, 160, 210), 1);
            e.Graphics.DrawRectangle(pen, 0, 0, _card.Width - 1, _card.Height - 1);
        };

        var lblWelcome = new Label
        {
            Text = "Welcome Back",
            Font = new Font("Segoe UI", 18F, FontStyle.Bold),
            ForeColor = Color.FromArgb(16, 42, 84),
            BackColor = Color.Transparent,
            AutoSize = true,
            Location = new Point(24, 20)
        };

        var lblSignIn = new Label
        {
            Text = "Sign in to access your hospital workspace.",
            Font = new Font("Segoe UI", 9.5F),
            ForeColor = Color.FromArgb(70, 90, 120),
            BackColor = Color.Transparent,
            AutoSize = true,
            Location = new Point(26, 70)
        };

        var lblUsername = new Label
        {
            Text = "Username or Email",
            Font = new Font("Segoe UI", 9.5F, FontStyle.Bold),
            AutoSize = true,
            Location = new Point(24, 112),
            ForeColor = Color.FromArgb(16, 42, 84),
            BackColor = Color.Transparent
        };

        _txtUsername.Location = new Point(24, 138);
        _txtUsername.Size = new Size(370, 30);
        _txtUsername.MaxLength = 50;
        _txtUsername.Font = new Font("Segoe UI", 10.5F);
        _txtUsername.BackColor = Color.White;
        _txtUsername.ForeColor = Color.FromArgb(33, 37, 41);
        _txtUsername.BorderStyle = BorderStyle.FixedSingle;
        _txtUsername.PlaceholderText = "Enter your username or email";

        var lblPassword = new Label
        {
            Text = "Enter your password",
            Font = new Font("Segoe UI", 9.5F, FontStyle.Bold),
            AutoSize = true,
            Location = new Point(24, 184),
            ForeColor = Color.FromArgb(16, 42, 84),
            BackColor = Color.Transparent
        };

        _txtPassword.Location = new Point(24, 210);
        _txtPassword.Size = new Size(370, 30);
        _txtPassword.UseSystemPasswordChar = true;
        _txtPassword.MaxLength = 100;
        _txtPassword.Font = new Font("Segoe UI", 10.5F);
        _txtPassword.BackColor = Color.White;
        _txtPassword.ForeColor = Color.FromArgb(33, 37, 41);
        _txtPassword.BorderStyle = BorderStyle.FixedSingle;
        _txtPassword.PlaceholderText = "Enter your password";

        _chkShowPassword.Text = "Show password";
        _chkShowPassword.AutoSize = true;
        _chkShowPassword.Location = new Point(26, 250);
        _chkShowPassword.ForeColor = Color.FromArgb(70, 90, 120);
        _chkShowPassword.BackColor = Color.Transparent;
        _chkShowPassword.Font = new Font("Segoe UI", 9F);
        _chkShowPassword.CheckedChanged += (_, _) =>
            _txtPassword.UseSystemPasswordChar = !_chkShowPassword.Checked;

        _lblError.AutoSize = false;
        _lblError.Location = new Point(24, 278);
        _lblError.Size = new Size(370, 34);
        _lblError.ForeColor = Color.FromArgb(200, 40, 55);
        _lblError.BackColor = Color.Transparent;
        _lblError.Font = new Font("Segoe UI", 9F);

        _btnLogin.Text = "Sign In";
        _btnLogin.Location = new Point(24, 318);
        _btnLogin.Size = new Size(180, 44);
        _btnLogin.FlatStyle = FlatStyle.Flat;
        _btnLogin.FlatAppearance.BorderSize = 0;
        _btnLogin.BackColor = Color.FromArgb(0, 150, 136);
        _btnLogin.ForeColor = Color.White;
        _btnLogin.Font = new Font("Segoe UI", 10F, FontStyle.Bold);
        _btnLogin.Cursor = Cursors.Hand;
        _btnLogin.Click += BtnLogin_Click;

        _btnCancel.Text = "Cancel";
        _btnCancel.Location = new Point(214, 318);
        _btnCancel.Size = new Size(180, 44);
        _btnCancel.FlatStyle = FlatStyle.Flat;
        _btnCancel.FlatAppearance.BorderColor = Color.FromArgb(120, 150, 190);
        _btnCancel.BackColor = Color.White;
        _btnCancel.ForeColor = Color.FromArgb(16, 42, 84);
        _btnCancel.Cursor = Cursors.Hand;
        _btnCancel.Click += (_, _) =>
        {
            DialogResult = DialogResult.Cancel;
            Close();
        };

        var lnkForgot = new LinkLabel
        {
            Text = "Forgot Password?",
            AutoSize = true,
            Location = new Point(26, 376),
            LinkColor = Color.FromArgb(16, 70, 150),
            ActiveLinkColor = Color.FromArgb(0, 120, 200),
            Font = new Font("Segoe UI", 9F),
            BackColor = Color.Transparent,
            Cursor = Cursors.Hand
        };
        lnkForgot.LinkClicked += (_, _) =>
            MessageBox.Show(
                this,
                "Please contact an administrator to reset your password.",
                "Forgot Password",
                MessageBoxButtons.OK,
                MessageBoxIcon.Information);

        var lblSecurity = new Label
        {
            Text = "Authorized Personnel Only",
            Font = new Font("Segoe UI", 8.5F, FontStyle.Bold),
            ForeColor = Color.FromArgb(90, 110, 140),
            BackColor = Color.Transparent,
            AutoSize = true,
            Location = new Point(24, 412)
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
        _card.Controls.Add(lnkForgot);
        _card.Controls.Add(lblSecurity);

        rightArea.Controls.Add(_card);

        var lblFooter = new Label
        {
            Text = "© 2026 HOSPITAL MANAGEMENT SYSTEM. All rights reserved.",
            Font = new Font("Segoe UI", 8.5F),
            ForeColor = Color.FromArgb(230, 240, 255),
            BackColor = Color.Transparent,
            AutoSize = true,
            Location = new Point(24, 0)
        };
        rightArea.Controls.Add(lblFooter);

        void LayoutResponsive()
        {
            int desiredBrand = Math.Clamp((int)(_body.ClientSize.Width * 0.48), 400, 520);
            _brandPanel.Width = desiredBrand;

            int x = (rightArea.ClientSize.Width - _card.Width) / 2;
            int y = (rightArea.ClientSize.Height - _card.Height) / 2;
            _card.Location = new Point(Math.Max(16, x), Math.Max(16, y));
            lblFooter.Location = new Point(24, Math.Max(0, rightArea.ClientSize.Height - 26));
        }

        _body.Resize += (_, _) => LayoutResponsive();
        rightArea.Resize += (_, _) => LayoutResponsive();

        _body.Controls.Add(_brandPanel);
        _body.Controls.Add(rightArea);
        _brandPanel.BringToFront();
        rightArea.BringToFront();

        Controls.Add(_body);
        Controls.Add(titleBar);

        Shown += (_, _) => LayoutResponsive();

        AcceptButton = _btnLogin;
        CancelButton = _btnCancel;

        _txtUsername.Focus();
    }

    protected override void OnFormClosed(FormClosedEventArgs e)
    {
        _backgroundImage?.Dispose();
        base.OnFormClosed(e);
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