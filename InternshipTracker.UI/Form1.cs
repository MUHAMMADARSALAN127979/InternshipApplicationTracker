
using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;
using InternshipTracker.Business.Services;
using InternshipTracker.Data.Context;
using InternshipTracker.Domain.Enums;
using InternshipTracker.UI.Forms;

namespace InternshipTracker.UI;

public partial class Form1 : Form
{
    // ---------- Design tokens ----------
    private static readonly Color SidebarColor = Color.FromArgb(17, 34, 58);
    private static readonly Color BackdropRing = Color.FromArgb(28, 50, 82);
    private static readonly Color Accent = Color.FromArgb(14, 138, 125);
    private static readonly Color AccentDark = Color.FromArgb(10, 110, 100);
    private static readonly Color AccentSoft = Color.FromArgb(224, 244, 241);
    private static readonly Color WorkspaceColor = Color.FromArgb(243, 245, 249);
    private static readonly Color CardBorder = Color.FromArgb(222, 228, 237);
    private static readonly Color InputFill = Color.FromArgb(250, 251, 253);
    private static readonly Color InputBorder = Color.FromArgb(205, 213, 225);
    private static readonly Color InkColor = Color.FromArgb(27, 42, 65);
    private static readonly Color LabelColor = Color.FromArgb(55, 70, 90);
    private static readonly Color MutedColor = Color.FromArgb(107, 122, 144);

    private readonly AuthenticationService _authenticationService;
    private readonly RegistrationService _registrationService;
    private readonly ApplicationDbContext _dbContext;
    private readonly PlacementOfficerApplicationService _placementOfficerApplicationService;
    private readonly InterviewService _interviewService;
    private readonly CompanyProfileService _companyProfileService;
    private readonly EmployerInternshipService _employerInternshipService;
    private readonly EmployerApplicationService _employerApplicationService;
    private readonly StudentInternshipService _studentInternshipService;
    private readonly StudentApplicationService _studentApplicationService;
    private readonly StudentProfileService _studentProfileService;

    private TextBox _emailTextBox = new();
    private TextBox _passwordTextBox = new();
    private ComboBox _roleComboBox = new();
    private Label _messageLabel = new();

    private Panel _loginCard = new();
    private Panel _rightPanel = new();
    private Panel _leftPanel = new();

    private bool _returningFromDashboard;

    public Form1(
        AuthenticationService authenticationService,
        RegistrationService registrationService,
        ApplicationDbContext dbContext,
        PlacementOfficerApplicationService placementOfficerApplicationService,
        InterviewService interviewService,
        CompanyProfileService companyProfileService,
        EmployerInternshipService employerInternshipService,
        EmployerApplicationService employerApplicationService,
        StudentInternshipService studentInternshipService,
        StudentApplicationService studentApplicationService,
        StudentProfileService studentProfileService)
    {
        InitializeComponent();

        _authenticationService = authenticationService;
        _registrationService = registrationService;
        _dbContext = dbContext;
        _placementOfficerApplicationService = placementOfficerApplicationService;
        _interviewService = interviewService;
        _companyProfileService = companyProfileService;
        _employerInternshipService = employerInternshipService;
        _employerApplicationService = employerApplicationService;
        _studentInternshipService = studentInternshipService;
        _studentApplicationService = studentApplicationService;
        _studentProfileService = studentProfileService;

        BuildInterface();

        FormClosing += Form1_FormClosing;
    }

    // =====================================================================
    // DPI helpers
    // =====================================================================

    private static int S(Control control, int value)
    {
        return (int)Math.Round(value * control.DeviceDpi / 96.0);
    }

    private int S(int value) => S(this, value);

    // =====================================================================
    // Interface construction
    // =====================================================================

    private void BuildInterface()
    {
        Controls.Clear();

        AutoScaleMode = AutoScaleMode.None;

        Text = "Internship Tracker | Welcome";
        StartPosition = FormStartPosition.CenterScreen;
        Size = new Size(S(1200), S(780));
        MinimumSize = new Size(S(1000), S(680));
        BackColor = WorkspaceColor;
        Font = new Font("Segoe UI", 10);

        BuildLeftPanel();
        BuildRightPanel();

        Controls.Add(_rightPanel);
        Controls.Add(_leftPanel);

        Resize += (_, _) => CenterLoginCard();
        CenterLoginCard();
    }

    private void BuildLeftPanel()
    {
        _leftPanel = new BackdropPanel
        {
            Dock = DockStyle.Left,
            Width = S(440),
            BackColor = SidebarColor
        };

        Panel brandRow = new Panel
        {
            Dock = DockStyle.Top,
            Height = S(120),
            BackColor = Color.Transparent
        };

        Panel tile = CreateLogoTile();

        Label brandName = new Label
        {
            Text = "Internship Tracker",
            AutoSize = true,
            Font = new Font("Segoe UI Semibold", 14),
            ForeColor = Color.White,
            BackColor = Color.Transparent
        };

        brandRow.Controls.Add(tile);
        brandRow.Controls.Add(brandName);

        brandRow.Layout += (_, _) =>
        {
            tile.Location = new Point(
                S(52),
                (brandRow.Height - tile.Height) / 2);

            brandName.Location = new Point(
                tile.Right + S(14),
                (brandRow.Height - brandName.Height) / 2);
        };

        FlowLayoutPanel story = new FlowLayoutPanel
        {
            FlowDirection = FlowDirection.TopDown,
            WrapContents = false,
            AutoSize = true,
            AutoSizeMode = AutoSizeMode.GrowAndShrink,
            BackColor = Color.Transparent,
            Margin = Padding.Empty,
            Padding = Padding.Empty
        };

        Panel accentLine = new Panel
        {
            BackColor = Accent,
            Size = new Size(S(64), S(4)),
            Margin = new Padding(0, 0, 0, S(24))
        };

        Label headline = new Label
        {
            Text = "Your journey towards a successful career starts here.",
            AutoSize = true,
            MaximumSize = new Size(S(336), 0),
            Font = new Font("Segoe UI Semibold", 24),
            ForeColor = Color.White,
            BackColor = Color.Transparent,
            Margin = Padding.Empty
        };

        story.Controls.Add(accentLine);
        story.Controls.Add(headline);

        Label footer = new Label
        {
            Text = "Student  •  Employer  •  University",
            Dock = DockStyle.Bottom,
            Height = S(72),
            Padding = new Padding(S(52), 0, 0, 0),
            TextAlign = ContentAlignment.MiddleLeft,
            Font = new Font("Segoe UI", 9.5f),
            ForeColor = Color.FromArgb(150, 170, 198),
            BackColor = Color.Transparent
        };

        _leftPanel.Controls.Add(story);
        _leftPanel.Controls.Add(footer);
        _leftPanel.Controls.Add(brandRow);

        _leftPanel.Layout += (_, _) =>
        {
            story.Location = new Point(
                S(52),
                Math.Max(
                    brandRow.Bottom,
                    (_leftPanel.Height - story.Height) / 2));
        };
    }

    private void BuildRightPanel()
    {
        _rightPanel = new Panel
        {
            Dock = DockStyle.Fill,
            BackColor = WorkspaceColor,
            AutoScroll = true
        };

        int fieldWidth = S(380);

        FlowLayoutPanel card = new CardPanel
        {
            FlowDirection = FlowDirection.TopDown,
            WrapContents = false,
            AutoSize = true,
            AutoSizeMode = AutoSizeMode.GrowAndShrink,
            BackColor = Color.White,
            Padding = new Padding(
                S(44), S(40), S(44), S(36))
        };

        _loginCard = card;

        Label heading = new Label
        {
            Text = "Welcome back",
            AutoSize = true,
            Font = new Font("Segoe UI Semibold", 24),
            ForeColor = InkColor,
            Margin = new Padding(0, 0, 0, S(4))
        };

        Label subtitle = new Label
        {
            Text = "Sign in to continue to your account",
            AutoSize = true,
            Font = new Font("Segoe UI", 10),
            ForeColor = MutedColor,
            Margin = new Padding(S(2), 0, 0, S(30))
        };

        Label emailLabel = CreateFieldLabel("Email address");

        _emailTextBox = CreateInputBox("Enter your email address");
        Panel emailField = WrapField(_emailTextBox, fieldWidth);

        Label passwordLabel = CreateFieldLabel("Password");

        _passwordTextBox = CreateInputBox("Enter your password");
        _passwordTextBox.UseSystemPasswordChar = true;
        Panel passwordField = WrapField(_passwordTextBox, fieldWidth);

        Label roleLabel = CreateFieldLabel("Login as");

        _roleComboBox = new ComboBox
        {
            DropDownStyle = ComboBoxStyle.DropDownList,
            Font = new Font("Segoe UI", 11),
            BackColor = InputFill,
            ForeColor = InkColor,
            FlatStyle = FlatStyle.Flat
        };

        _roleComboBox.Items.AddRange(new object[]
        {
            "Student",
            "Employer",
            "Placement Officer"
        });

        _roleComboBox.SelectedIndex = 0;

        Panel roleField = WrapField(_roleComboBox, fieldWidth);

        Button loginButton = new Button
        {
            Text = "Sign in",
            Size = new Size(fieldWidth, S(50)),
            Margin = new Padding(0, S(8), 0, S(12)),
            BackColor = Accent,
            ForeColor = Color.White,
            Font = new Font("Segoe UI Semibold", 11),
            FlatStyle = FlatStyle.Flat,
            Cursor = Cursors.Hand,
            UseVisualStyleBackColor = false
        };

        loginButton.FlatAppearance.BorderSize = 0;
        loginButton.FlatAppearance.MouseOverBackColor = AccentDark;
        loginButton.FlatAppearance.MouseDownBackColor = AccentDark;
        loginButton.Click += LoginButton_Click;

        Button registerButton = new Button
        {
            Text = "Create account",
            Size = new Size(fieldWidth, S(46)),
            Margin = Padding.Empty,
            BackColor = Color.White,
            ForeColor = Accent,
            Font = new Font("Segoe UI Semibold", 10),
            FlatStyle = FlatStyle.Flat,
            Cursor = Cursors.Hand,
            UseVisualStyleBackColor = false
        };

        registerButton.FlatAppearance.BorderColor = Accent;
        registerButton.FlatAppearance.BorderSize = 1;
        registerButton.FlatAppearance.MouseOverBackColor = AccentSoft;
        registerButton.FlatAppearance.MouseDownBackColor = AccentSoft;
        registerButton.Click += RegisterButton_Click;

        _messageLabel = new Label
        {
            AutoSize = false,
            Size = new Size(fieldWidth, S(48)),
            Margin = new Padding(0, S(10), 0, 0),
            Font = new Font("Segoe UI", 9),
            ForeColor = Color.Firebrick,
            TextAlign = ContentAlignment.MiddleCenter
        };

        card.Controls.Add(heading);
        card.Controls.Add(subtitle);
        card.Controls.Add(emailLabel);
        card.Controls.Add(emailField);
        card.Controls.Add(passwordLabel);
        card.Controls.Add(passwordField);
        card.Controls.Add(roleLabel);
        card.Controls.Add(roleField);
        card.Controls.Add(loginButton);
        card.Controls.Add(registerButton);
        card.Controls.Add(_messageLabel);

        _rightPanel.Controls.Add(_loginCard);

        _loginCard.SizeChanged += (_, _) => CenterLoginCard();
        _rightPanel.Layout += (_, _) => CenterLoginCard();
    }

    // =====================================================================
    // Building blocks
    // =====================================================================

    private Panel CreateLogoTile()
    {
        Panel tile = new Panel
        {
            Size = new Size(S(44), S(44)),
            BackColor = Color.Transparent
        };

        tile.Paint += (_, e) =>
        {
            e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;

            Rectangle r = new Rectangle(
                0, 0, tile.Width - 1, tile.Height - 1);

            using (GraphicsPath path = RoundedRect(r, S(10)))
            using (SolidBrush fill = new SolidBrush(Accent))
            {
                e.Graphics.FillPath(fill, path);
            }

            using Font tileFont =
                new Font("Segoe UI", 12, FontStyle.Bold);

            TextRenderer.DrawText(
                e.Graphics,
                "IT",
                tileFont,
                r,
                Color.White,
                TextFormatFlags.HorizontalCenter |
                TextFormatFlags.VerticalCenter |
                TextFormatFlags.NoPadding);
        };

        return tile;
    }

    private Label CreateFieldLabel(string text)
    {
        return new Label
        {
            Text = text,
            AutoSize = true,
            Font = new Font("Segoe UI Semibold", 9.5f),
            ForeColor = LabelColor,
            Margin = new Padding(S(2), 0, 0, S(6))
        };
    }

    private TextBox CreateInputBox(string placeholder)
    {
        return new TextBox
        {
            Font = new Font("Segoe UI", 11),
            BorderStyle = BorderStyle.None,
            BackColor = InputFill,
            ForeColor = InkColor,
            PlaceholderText = placeholder
        };
    }

    private Panel WrapField(Control input, int width)
    {
        int horizontalPad = S(14);

        Panel field = new Panel
        {
            Size = new Size(
                width,
                input.Font.Height + S(28)),
            Margin = new Padding(0, 0, 0, S(18)),
            BackColor = InputFill
        };

        bool focused = false;

        field.Paint += (_, e) =>
        {
            using Pen pen = new Pen(
                focused ? Accent : InputBorder,
                focused ? 2f : 1f);

            e.Graphics.DrawRectangle(
                pen,
                0,
                0,
                field.Width - 1,
                field.Height - 1);
        };

        input.Enter += (_, _) =>
        {
            focused = true;
            field.Invalidate();
        };

        input.Leave += (_, _) =>
        {
            focused = false;
            field.Invalidate();
        };

        field.Controls.Add(input);

        field.Layout += (_, _) =>
        {
            input.Width = field.Width - horizontalPad * 2;

            input.Location = new Point(
                horizontalPad,
                (field.Height - input.Height) / 2);
        };

        return field;
    }

    private void CenterLoginCard()
    {
        if (_rightPanel == null || _loginCard == null)
            return;

        int x = (_rightPanel.ClientSize.Width - _loginCard.Width) / 2;
        int y = (_rightPanel.ClientSize.Height - _loginCard.Height) / 2;

        _loginCard.Location = new Point(
            Math.Max(10, x),
            Math.Max(10, y));
    }

    private static GraphicsPath RoundedRect(
        Rectangle bounds,
        int radius)
    {
        int d = Math.Max(2, radius * 2);

        GraphicsPath path = new GraphicsPath();

        path.AddArc(bounds.X, bounds.Y, d, d, 180, 90);
        path.AddArc(bounds.Right - d, bounds.Y, d, d, 270, 90);
        path.AddArc(
            bounds.Right - d,
            bounds.Bottom - d,
            d,
            d,
            0,
            90);

        path.AddArc(
            bounds.X,
            bounds.Bottom - d,
            d,
            d,
            90,
            90);

        path.CloseFigure();

        return path;
    }

    // =====================================================================
    // Behaviour
    // =====================================================================

    private void RegisterButton_Click(object? sender, EventArgs e)
    {
        using RegisterForm registerForm =
            new RegisterForm(_registrationService);

        if (registerForm.ShowDialog(this) == DialogResult.OK)
        {
            _messageLabel.ForeColor = Color.DarkGreen;
            _messageLabel.Text =
                "Account created. Please sign in.";

            _emailTextBox.Focus();
        }
    }

    private async void LoginButton_Click(
        object? sender,
        EventArgs e)
    {
        if (string.IsNullOrWhiteSpace(_emailTextBox.Text))
        {
            ShowMessage("Please enter your email address.");
            return;
        }

        if (string.IsNullOrWhiteSpace(_passwordTextBox.Text))
        {
            ShowMessage("Please enter your password.");
            return;
        }

        UserRole selectedRole = _roleComboBox.SelectedIndex switch
        {
            0 => UserRole.Student,
            1 => UserRole.Employer,
            2 => UserRole.PlacementOfficer,
            _ => UserRole.Student
        };

        Button? loginButton = sender as Button;

        try
        {
            if (loginButton != null)
                loginButton.Enabled = false;

            _messageLabel.ForeColor = Color.DarkBlue;
            _messageLabel.Text = "Authenticating...";

            var user = await _authenticationService.LoginAsync(
                _emailTextBox.Text,
                _passwordTextBox.Text,
                selectedRole);

            if (user == null)
            {
                ShowMessage(
                    "Invalid email, password, or account role.");

                return;
            }

            string notificationToken =
                AuthenticationService.CreateNotificationToken(user);

            DashboardForm dashboard = new DashboardForm(
                user,
                _dbContext,
                _placementOfficerApplicationService,
                _interviewService,
                _companyProfileService,
                _employerInternshipService,
                _employerApplicationService,
                _studentInternshipService,
                _studentApplicationService,
                _studentProfileService,
                notificationToken);

            // When the dashboard closes because of logout,
            // show this existing login form again.
            dashboard.FormClosed += (_, _) =>
            {
                if (IsDisposed || Disposing)
                    return;

                _returningFromDashboard = true;

                _passwordTextBox.Clear();
                _messageLabel.Text = "";
                _messageLabel.ForeColor = Color.Firebrick;

                Show();
                WindowState = FormWindowState.Normal;
                Activate();

                _returningFromDashboard = false;
            };

            Hide();
            dashboard.Show();
        }
        catch (InvalidOperationException ex)
        {
            System.Diagnostics.Debug.WriteLine(ex);

            ShowMessage(
                "Login succeeded, but notification security " +
                "could not be initialized. Check the notification secret.");
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine(ex);

            ShowMessage(
                "Login failed. Please check your database connection.");
        }
        finally
        {
            if (loginButton != null && !loginButton.IsDisposed)
                loginButton.Enabled = true;
        }
    }

    private void ShowMessage(string message)
    {
        _messageLabel.ForeColor = Color.Firebrick;
        _messageLabel.Text = message;
    }

    private void Form1_FormClosing(
        object? sender,
        FormClosingEventArgs e)
    {
        // Keep the login form alive while the dashboard is open.
        // Normal application exit is still allowed when the user
        // closes the login form itself.
        if (_returningFromDashboard)
            e.Cancel = true;
    }

    // =====================================================================
    // Supporting controls
    // =====================================================================

    private sealed class BackdropPanel : Panel
    {
        public BackdropPanel()
        {
            DoubleBuffered = true;
            ResizeRedraw = true;
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);

            e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;

            using Pen ring = new Pen(
                BackdropRing,
                S(this, 2));

            int large = S(this, 620);
            int small = S(this, 420);

            e.Graphics.DrawEllipse(
                ring,
                Width - large / 2,
                Height - large / 2 - S(this, 40),
                large,
                large);

            e.Graphics.DrawEllipse(
                ring,
                Width - small / 2,
                Height - small / 2 - S(this, 40),
                small,
                small);
        }
    }

    private sealed class CardPanel : FlowLayoutPanel
    {
        public CardPanel()
        {
            DoubleBuffered = true;
            ResizeRedraw = true;
        }

        protected override void OnPaintBackground(PaintEventArgs e)
        {
            Graphics g = e.Graphics;

            g.Clear(Parent?.BackColor ?? WorkspaceColor);
            g.SmoothingMode = SmoothingMode.AntiAlias;

            Rectangle body = new Rectangle(
                0, 0, Width - 1, Height - 1);

            using GraphicsPath path =
                RoundedRect(body, S(this, 14));

            using SolidBrush fill =
                new SolidBrush(Color.White);

            using Pen border =
                new Pen(CardBorder, 1f);

            g.FillPath(fill, path);
            g.DrawPath(border, path);
        }
    }
}
