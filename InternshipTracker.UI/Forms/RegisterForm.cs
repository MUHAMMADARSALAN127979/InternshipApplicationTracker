using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;
using InternshipTracker.Business.Services;

namespace InternshipTracker.UI.Forms;

public class RegisterForm : Form
{
    // ---------- Design tokens (shared with Form1 and DashboardForm) ----------
    private static readonly Color Accent = Color.FromArgb(14, 138, 125);
    private static readonly Color AccentDark = Color.FromArgb(10, 110, 100);
    private static readonly Color WorkspaceColor = Color.FromArgb(243, 245, 249);
    private static readonly Color CardBorder = Color.FromArgb(222, 228, 237);
    private static readonly Color InputFill = Color.FromArgb(250, 251, 253);
    private static readonly Color InputBorder = Color.FromArgb(205, 213, 225);
    private static readonly Color InkColor = Color.FromArgb(27, 42, 65);
    private static readonly Color LabelColor = Color.FromArgb(55, 70, 90);
    private static readonly Color MutedColor = Color.FromArgb(107, 122, 144);

    private readonly RegistrationService _registrationService;

    private TextBox _nameTextBox = new();
    private TextBox _emailTextBox = new();
    private TextBox _passwordTextBox = new();

    private ComboBox _roleComboBox = new();

    private Panel _studentPanel = new();
    private Panel _employerPanel = new();

    private TextBox _studentNumberTextBox = new();
    private TextBox _degreeProgramTextBox = new();
    private TextBox _phoneTextBox = new();

    private TextBox _companyNameTextBox = new();
    private TextBox _companyDescriptionTextBox = new();
    private TextBox _companyAddressTextBox = new();
    private TextBox _jobTitleTextBox = new();

    private Label _messageLabel = new();
    private Button _registerButton = new();

    public RegisterForm(RegistrationService registrationService)
    {
        _registrationService = registrationService;

        InitializeUI();
    }

    // =====================================================================
    //  DPI helpers
    // =====================================================================

    private static int S(Control control, int value)
    {
        return (int)Math.Round(value * control.DeviceDpi / 96.0);
    }

    private int S(int value) => S(this, value);

    // =====================================================================
    //  Styling only: everything below builds the interface
    // =====================================================================

    private void InitializeUI()
    {
        AutoScaleMode = AutoScaleMode.None;

        Text = "Internship Tracker | Create Account";
        StartPosition = FormStartPosition.CenterParent;
        BackColor = WorkspaceColor;
        Font = new Font("Segoe UI", 10);

        // Fit the window to the screen so small displays scroll instead of clipping.
        int maxHeight = Screen.FromPoint(Cursor.Position).WorkingArea.Height - S(40);
        Size = new Size(S(800), Math.Min(S(900), maxHeight));
        MinimumSize = new Size(S(720), Math.Min(S(600), maxHeight));

        int fullWidth = S(540);
        int halfWidth = S(260);
        int columnGap = S(20);

        // Scrolling host that keeps the card horizontally centred.
        FlowLayoutPanel host = new FlowLayoutPanel
        {
            Dock = DockStyle.Fill,
            FlowDirection = FlowDirection.TopDown,
            WrapContents = false,
            AutoScroll = true,
            BackColor = WorkspaceColor
        };

        FlowLayoutPanel card = new CardPanel
        {
            FlowDirection = FlowDirection.TopDown,
            WrapContents = false,
            AutoSize = true,
            AutoSizeMode = AutoSizeMode.GrowAndShrink,
            BackColor = Color.White,
            Padding = new Padding(S(44), S(38), S(44), S(34)),
            Margin = new Padding(S(10), S(24), 0, S(24))
        };

        // ---------- Header ----------
        Label heading = new Label
        {
            Text = "Create your account",
            AutoSize = true,
            Font = new Font("Segoe UI Semibold", 22),
            ForeColor = InkColor,
            Margin = new Padding(0, 0, 0, S(4))
        };

        Label subtitle = new Label
        {
            Text = "Fill in your details to get started.",
            AutoSize = true,
            ForeColor = MutedColor,
            Margin = new Padding(S(2), 0, 0, S(26))
        };

        // ---------- Account fields ----------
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
            "Employer"
        });

        _roleComboBox.SelectedIndex = 0;
        _roleComboBox.SelectedIndexChanged += RoleComboBox_SelectedIndexChanged;

        _nameTextBox = CreateTextBox("Enter your full name");
        _emailTextBox = CreateTextBox("Enter your email address");

        _passwordTextBox = CreateTextBox("Minimum 8 characters");
        _passwordTextBox.UseSystemPasswordChar = true;

        // ---------- Student fields ----------
        _studentNumberTextBox = CreateTextBox("Enter student number");
        _degreeProgramTextBox = CreateTextBox("Enter degree program");
        _phoneTextBox = CreateTextBox("Enter phone number");

        FlowLayoutPanel studentPanel = CreateSection();
        studentPanel.Controls.Add(CreateRow(
            CreateFieldGroup("Student number", _studentNumberTextBox, halfWidth, columnGap),
            CreateFieldGroup("Phone number", _phoneTextBox, halfWidth, 0)));
        studentPanel.Controls.Add(
            CreateFieldGroup("Degree program", _degreeProgramTextBox, fullWidth, 0));
        _studentPanel = studentPanel;

        // ---------- Employer fields ----------
        _companyNameTextBox = CreateTextBox("Enter company name");
        _jobTitleTextBox = CreateTextBox("Enter your job title");
        _companyAddressTextBox = CreateTextBox("Enter company address");

        _companyDescriptionTextBox = new TextBox
        {
            Multiline = true,
            ScrollBars = ScrollBars.Vertical,
            Font = new Font("Segoe UI", 10.5f),
            BorderStyle = BorderStyle.None,
            BackColor = InputFill,
            ForeColor = InkColor,
            PlaceholderText = "Describe your company"
        };

        FlowLayoutPanel employerPanel = CreateSection();
        employerPanel.Visible = false;
        employerPanel.Controls.Add(CreateRow(
            CreateFieldGroup("Company name", _companyNameTextBox, halfWidth, columnGap),
            CreateFieldGroup("Your job title", _jobTitleTextBox, halfWidth, 0)));
        employerPanel.Controls.Add(
            CreateFieldGroup("Company description", _companyDescriptionTextBox,
                fullWidth, 0, S(96)));
        employerPanel.Controls.Add(
            CreateFieldGroup("Company address", _companyAddressTextBox, fullWidth, 0));
        _employerPanel = employerPanel;

        // ---------- Message and action ----------
        _messageLabel = new Label
        {
            AutoSize = false,
            Size = new Size(fullWidth, S(44)),
            Margin = new Padding(0, S(2), 0, S(6)),
            ForeColor = Color.Firebrick,
            TextAlign = ContentAlignment.MiddleCenter,
            Font = new Font("Segoe UI", 9)
        };

        _registerButton = new Button
        {
            Text = "Create account",
            Size = new Size(fullWidth, S(50)),
            Margin = Padding.Empty,
            BackColor = Accent,
            ForeColor = Color.White,
            Font = new Font("Segoe UI Semibold", 11),
            FlatStyle = FlatStyle.Flat,
            Cursor = Cursors.Hand,
            UseVisualStyleBackColor = false
        };

        _registerButton.FlatAppearance.BorderSize = 0;
        _registerButton.FlatAppearance.MouseOverBackColor = AccentDark;
        _registerButton.FlatAppearance.MouseDownBackColor = AccentDark;
        _registerButton.Click += RegisterButton_Click;

        // ---------- Assemble ----------
        card.Controls.Add(heading);
        card.Controls.Add(subtitle);
        card.Controls.Add(
            CreateFieldGroup("Register as", _roleComboBox, fullWidth, 0));
        card.Controls.Add(CreateRow(
            CreateFieldGroup("Full name", _nameTextBox, halfWidth, columnGap),
            CreateFieldGroup("Email address", _emailTextBox, halfWidth, 0)));
        card.Controls.Add(
            CreateFieldGroup("Password", _passwordTextBox, fullWidth, 0));
        card.Controls.Add(_studentPanel);
        card.Controls.Add(_employerPanel);
        card.Controls.Add(_messageLabel);
        card.Controls.Add(_registerButton);

        host.Controls.Add(card);
        Controls.Add(host);

        // Keep the card centred; the margin is recalculated when the window or card resizes.
        void CenterCard()
        {
            int left = Math.Max(S(10), (host.ClientSize.Width - card.Width) / 2);
            if (card.Margin.Left != left)
                card.Margin = new Padding(left, S(24), 0, S(24));
        }

        host.SizeChanged += (_, _) => CenterCard();
        card.SizeChanged += (_, _) => CenterCard();
        CenterCard();
    }

    // ---------- Building blocks ----------

    private TextBox CreateTextBox(string placeholder)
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

    /// <summary>Label stacked above a bordered field.</summary>
    private FlowLayoutPanel CreateFieldGroup(
        string labelText, Control input, int width, int rightGap, int fieldHeight = 0)
    {
        FlowLayoutPanel group = new FlowLayoutPanel
        {
            FlowDirection = FlowDirection.TopDown,
            WrapContents = false,
            AutoSize = true,
            AutoSizeMode = AutoSizeMode.GrowAndShrink,
            BackColor = Color.White,
            Margin = new Padding(0, 0, rightGap, S(18)),
            Padding = Padding.Empty
        };

        Label label = new Label
        {
            Text = labelText,
            AutoSize = true,
            Font = new Font("Segoe UI Semibold", 9.5f),
            ForeColor = LabelColor,
            Margin = new Padding(S(2), 0, 0, S(6))
        };

        group.Controls.Add(label);
        group.Controls.Add(WrapField(input, width, fieldHeight));
        return group;
    }

    private FlowLayoutPanel CreateRow(params Control[] groups)
    {
        FlowLayoutPanel row = new FlowLayoutPanel
        {
            FlowDirection = FlowDirection.LeftToRight,
            WrapContents = false,
            AutoSize = true,
            AutoSizeMode = AutoSizeMode.GrowAndShrink,
            BackColor = Color.White,
            Margin = Padding.Empty,
            Padding = Padding.Empty
        };
        row.Controls.AddRange(groups);
        return row;
    }

    /// <summary>Stack of fields that can be shown or hidden as one block.</summary>
    private FlowLayoutPanel CreateSection()
    {
        return new FlowLayoutPanel
        {
            FlowDirection = FlowDirection.TopDown,
            WrapContents = false,
            AutoSize = true,
            AutoSizeMode = AutoSizeMode.GrowAndShrink,
            BackColor = Color.White,
            Margin = Padding.Empty,
            Padding = Padding.Empty
        };
    }

    /// <summary>
    /// Puts a borderless input inside a bordered field; the border turns teal on focus.
    /// Works for single-line and multiline TextBox and for ComboBox.
    /// </summary>
    private Panel WrapField(Control input, int width, int height)
    {
        int padX = S(14);
        int padY = S(10);
        bool multiline = input is TextBox { Multiline: true };

        Panel field = new Panel
        {
            Size = new Size(width, height > 0 ? height : input.Font.Height + S(28)),
            Margin = Padding.Empty,
            BackColor = InputFill
        };

        bool focused = false;

        field.Paint += (_, e) =>
        {
            using Pen pen = new Pen(focused ? Accent : InputBorder, focused ? 2f : 1f);
            e.Graphics.DrawRectangle(pen, 0, 0, field.Width - 1, field.Height - 1);
        };

        input.Enter += (_, _) => { focused = true; field.Invalidate(); };
        input.Leave += (_, _) => { focused = false; field.Invalidate(); };

        field.Controls.Add(input);
        field.Layout += (_, _) =>
        {
            input.Width = field.Width - padX * 2;

            if (multiline)
            {
                input.Height = field.Height - padY * 2;
                input.Location = new Point(padX, padY);
            }
            else
            {
                input.Location = new Point(padX, (field.Height - input.Height) / 2);
            }
        };

        return field;
    }

    private static GraphicsPath RoundedRect(Rectangle bounds, int radius)
    {
        int d = Math.Max(2, radius * 2);
        GraphicsPath path = new GraphicsPath();
        path.AddArc(bounds.X, bounds.Y, d, d, 180, 90);
        path.AddArc(bounds.Right - d, bounds.Y, d, d, 270, 90);
        path.AddArc(bounds.Right - d, bounds.Bottom - d, d, d, 0, 90);
        path.AddArc(bounds.X, bounds.Bottom - d, d, d, 90, 90);
        path.CloseFigure();
        return path;
    }

    // =====================================================================
    //  Behaviour (unchanged)
    // =====================================================================

    private void RoleComboBox_SelectedIndexChanged(
        object? sender,
        EventArgs e)
    {
        bool isStudent = _roleComboBox.SelectedIndex == 0;

        _studentPanel.Visible = isStudent;
        _employerPanel.Visible = !isStudent;

        _messageLabel.Text = string.Empty;
    }

    private async void RegisterButton_Click(
        object? sender,
        EventArgs e)
    {
        if (string.IsNullOrWhiteSpace(_nameTextBox.Text) ||
            string.IsNullOrWhiteSpace(_emailTextBox.Text) ||
            string.IsNullOrWhiteSpace(_passwordTextBox.Text))
        {
            ShowMessage("Please complete all required account fields.");
            return;
        }

        _registerButton.Enabled = false;
        _messageLabel.ForeColor = Color.DarkBlue;
        _messageLabel.Text = "Creating your account...";

        try
        {
            if (_roleComboBox.SelectedIndex == 0)
            {
                await _registrationService.RegisterStudentAsync(
                    _nameTextBox.Text,
                    _emailTextBox.Text,
                    _passwordTextBox.Text,
                    _studentNumberTextBox.Text,
                    _degreeProgramTextBox.Text,
                    _phoneTextBox.Text);
            }
            else
            {
                await _registrationService.RegisterEmployerAsync(
                    _nameTextBox.Text,
                    _emailTextBox.Text,
                    _passwordTextBox.Text,
                    _companyNameTextBox.Text,
                    _companyDescriptionTextBox.Text,
                    _companyAddressTextBox.Text,
                    _jobTitleTextBox.Text);
            }

            MessageBox.Show(
                "Your account has been created successfully.",
                "Registration Successful",
                MessageBoxButtons.OK,
                MessageBoxIcon.Information);

            DialogResult = DialogResult.OK;
            Close();
        }
        catch (ArgumentException ex)
        {
            ShowMessage(ex.Message);
        }
        catch (InvalidOperationException ex)
        {
            ShowMessage(ex.Message);
        }
        catch (Exception)
        {
            ShowMessage(
                "Registration failed. Please check your database connection.");
        }
        finally
        {
            if (!IsDisposed)
                _registerButton.Enabled = true;
        }
    }

    private void ShowMessage(string message)
    {
        _messageLabel.ForeColor = Color.Firebrick;
        _messageLabel.Text = message;
    }

    // =====================================================================
    //  Supporting control (painting only)
    // =====================================================================

    /// <summary>White rounded card with a hairline border.</summary>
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

            Rectangle body = new Rectangle(0, 0, Width - 1, Height - 1);
            using GraphicsPath path = RoundedRect(body, S(this, 14));
            using SolidBrush fill = new SolidBrush(Color.White);
            using Pen border = new Pen(CardBorder, 1f);

            g.FillPath(fill, path);
            g.DrawPath(border, path);
        }
    }
}
