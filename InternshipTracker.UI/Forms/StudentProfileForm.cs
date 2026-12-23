using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.IO;
using System.Threading.Tasks;
using System.Windows.Forms;
using InternshipTracker.Business.Services;

namespace InternshipTracker.UI.Forms;

public class StudentProfileForm : Form
{
    // ---------- Design tokens (shared with the other forms) ----------
    private static readonly Color Ink = Color.FromArgb(27, 42, 65);
    private static readonly Color Accent = Color.FromArgb(14, 138, 125);
    private static readonly Color AccentDark = Color.FromArgb(10, 110, 100);
    private static readonly Color AccentSoft = Color.FromArgb(224, 244, 241);
    private static readonly Color Background = Color.FromArgb(243, 245, 249);
    private static readonly Color CardBorder = Color.FromArgb(222, 228, 237);
    private static readonly Color FieldFill = Color.FromArgb(250, 251, 253);
    private static readonly Color FieldFillReadOnly = Color.FromArgb(240, 243, 248);
    private static readonly Color FieldBorder = Color.FromArgb(205, 213, 225);
    private static readonly Color Muted = Color.FromArgb(107, 122, 144);

    private readonly StudentProfileService _profileService;
    private readonly int _userId;

    private TextBox txtName = null!;
    private TextBox txtEmail = null!;
    private TextBox txtStudentNumber = null!;
    private TextBox txtDegreeProgram = null!;
    private TextBox txtPhoneNumber = null!;

    private Label lblCvStatus = null!;
    private Label lblAvatar = null!;
    private Label lblHeaderName = null!;

    private Button btnUploadCv = null!;
    private Button btnDeleteCv = null!;
    private Button btnSave = null!;

    private string? _selectedCvPath;
    private string? _currentCvPath;

    // Colours used by the behaviour code below.
    private readonly Color backgroundColor = Background;
    private readonly Color primaryColor = Accent;
    private readonly Color textColor = Ink;
    private readonly Color mutedColor = Muted;

    public StudentProfileForm(
        StudentProfileService profileService,
        int userId)
    {
        _profileService = profileService;
        _userId = userId;

        InitializeDashboard();

        Shown += async (_, _) => await LoadProfileAsync();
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

    private void InitializeDashboard()
    {
        AutoScaleMode = AutoScaleMode.None;

        Text = "My Profile";
        StartPosition = FormStartPosition.CenterScreen;
        BackColor = backgroundColor;
        Font = new Font("Segoe UI", 9.5f);

        // Never open larger than the screen's working area.
        Rectangle area = Screen.FromPoint(Cursor.Position).WorkingArea;
        Size = new Size(
            Math.Min(S(1120), area.Width - S(40)),
            Math.Min(S(860), area.Height - S(40)));
        MinimumSize = new Size(
            Math.Min(S(900), area.Width),
            Math.Min(S(620), area.Height));

        // The scroller keeps everything reachable on small screens or high DPI.
        Panel scroller = new Panel
        {
            Dock = DockStyle.Fill,
            AutoScroll = true,
            BackColor = backgroundColor
        };

        TableLayoutPanel root = new TableLayoutPanel
        {
            Dock = DockStyle.Top,
            AutoSize = true,
            AutoSizeMode = AutoSizeMode.GrowAndShrink,
            ColumnCount = 1,
            Padding = new Padding(S(32), S(26), S(32), S(28)),
            BackColor = backgroundColor
        };
        root.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));

        root.Controls.Add(BuildPageHeader());
        root.Controls.Add(BuildProfileCard());
        root.Controls.Add(BuildContent());
        root.Controls.Add(BuildSaveBar());

        scroller.Controls.Add(root);
        Controls.Add(scroller);
    }

    private Control BuildPageHeader()
    {
        FlowLayoutPanel header = new FlowLayoutPanel
        {
            Dock = DockStyle.Fill,
            FlowDirection = FlowDirection.TopDown,
            WrapContents = false,
            AutoSize = true,
            AutoSizeMode = AutoSizeMode.GrowAndShrink,
            BackColor = backgroundColor,
            Margin = new Padding(0, 0, 0, S(18)),
            Padding = Padding.Empty
        };

        Label lblTitle = new Label
        {
            Text = "My profile",
            AutoSize = true,
            Font = new Font("Segoe UI Semibold", 22),
            ForeColor = textColor,
            Margin = new Padding(0, 0, 0, S(2))
        };

        Label lblSubtitle = new Label
        {
            Text = "Manage your personal information and CV",
            AutoSize = true,
            Font = new Font("Segoe UI", 10),
            ForeColor = mutedColor,
            Margin = new Padding(S(3), 0, 0, 0)
        };

        header.Controls.Add(lblTitle);
        header.Controls.Add(lblSubtitle);
        return header;
    }

    private Control BuildProfileCard()
    {
        CardTable card = CreateCard();
        card.Padding = new Padding(S(26), S(22), S(26), S(22));

        // Two columns: avatar and name.
        card.ColumnStyles.Clear();
        card.ColumnCount = 2;
        card.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, S(108)));
        card.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));

        lblAvatar = new AvatarLabel
        {
            Text = "S",
            Size = new Size(S(84), S(84)),
            Anchor = AnchorStyles.Left,
            Margin = Padding.Empty,
            ForeColor = primaryColor,
            Font = new Font("Segoe UI Semibold", 26)
        };

        FlowLayoutPanel text = new FlowLayoutPanel
        {
            FlowDirection = FlowDirection.TopDown,
            WrapContents = false,
            AutoSize = true,
            AutoSizeMode = AutoSizeMode.GrowAndShrink,
            Anchor = AnchorStyles.Left,
            BackColor = Color.White,
            Margin = Padding.Empty,
            Padding = Padding.Empty
        };

        lblHeaderName = new Label
        {
            Text = "Student Profile",
            AutoSize = true,
            Font = new Font("Segoe UI Semibold", 19),
            ForeColor = textColor,
            Margin = new Padding(0, 0, 0, S(2))
        };

        Label lblRole = new Label
        {
            Text = "Student account",
            AutoSize = true,
            Font = new Font("Segoe UI Semibold", 10),
            ForeColor = primaryColor,
            Margin = new Padding(S(2), 0, 0, 0)
        };

        text.Controls.Add(lblHeaderName);
        text.Controls.Add(lblRole);

        card.Controls.Add(lblAvatar, 0, 0);
        card.Controls.Add(text, 1, 0);
        return card;
    }

    private Control BuildContent()
    {
        TableLayoutPanel content = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            AutoSize = true,
            AutoSizeMode = AutoSizeMode.GrowAndShrink,
            ColumnCount = 2,
            Margin = Padding.Empty,
            BackColor = backgroundColor
        };
        content.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 58));
        content.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 42));

        // ---- Personal information (left) ----
        CardTable detailsCard = CreateCard();
        detailsCard.Margin = new Padding(0, 0, S(10), S(18));

        AddHeading(detailsCard, "Personal information");

        txtName = AddField(detailsCard, "Full name", "Your full name", true);
        txtEmail = AddField(detailsCard, "Email address", "Your email address", true);
        txtStudentNumber = AddField(detailsCard, "Student number", "Enter student number");
        txtDegreeProgram = AddField(detailsCard, "Degree program", "Enter degree program");

        // ---- CV and contact (right) ----
        TableLayoutPanel right = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            AutoSize = true,
            AutoSizeMode = AutoSizeMode.GrowAndShrink,
            ColumnCount = 1,
            Margin = new Padding(S(10), 0, 0, 0),
            BackColor = backgroundColor
        };
        right.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));

        CardTable cvCard = CreateCard();
        cvCard.Margin = new Padding(0, 0, 0, S(18));

        AddHeading(cvCard, "CV management");

        Label lblCvDescription = new Label
        {
            Text = "Keep your latest CV uploaded for internship applications.",
            Dock = DockStyle.Fill,
            AutoSize = false,
            Height = S(46),
            ForeColor = mutedColor,
            Font = new Font("Segoe UI", 9.5f),
            Margin = new Padding(S(2), 0, 0, S(6))
        };
        cvCard.Controls.Add(lblCvDescription);

        lblCvStatus = new Label
        {
            Text = "Checking CV...",
            Dock = DockStyle.Fill,
            AutoSize = false,
            AutoEllipsis = true,
            Height = S(32),
            TextAlign = ContentAlignment.MiddleLeft,
            Font = new Font("Segoe UI Semibold", 9.5f),
            ForeColor = mutedColor,
            Margin = new Padding(S(2), 0, 0, S(12))
        };
        cvCard.Controls.Add(lblCvStatus);

        btnUploadCv = CreateButton(
            "⬆  Upload CV",
            primaryColor,
            Color.White,
            AccentDark,
            new Size(S(150), S(44)));
        btnUploadCv.Margin = new Padding(0, 0, S(12), 0);
        btnUploadCv.Click += BtnUploadCv_Click;

        btnDeleteCv = CreateButton(
            "Delete CV",
            Color.FromArgb(253, 236, 236),
            Color.FromArgb(176, 58, 58),
            Color.FromArgb(250, 220, 220),
            new Size(S(130), S(44)));
        btnDeleteCv.Margin = Padding.Empty;
        btnDeleteCv.Click += BtnDeleteCv_Click;
        btnDeleteCv.Enabled = false;

        FlowLayoutPanel cvButtons = new FlowLayoutPanel
        {
            Dock = DockStyle.Fill,
            FlowDirection = FlowDirection.LeftToRight,
            WrapContents = true,
            AutoSize = true,
            AutoSizeMode = AutoSizeMode.GrowAndShrink,
            BackColor = Color.White,
            Margin = new Padding(0, 0, 0, S(16)),
            Padding = Padding.Empty
        };
        cvButtons.Controls.Add(btnUploadCv);
        cvButtons.Controls.Add(btnDeleteCv);
        cvCard.Controls.Add(cvButtons);

        CardTable contactCard = CreateCard();
        contactCard.Margin = new Padding(0, 0, 0, S(18));

        AddHeading(contactCard, "Contact information");
        txtPhoneNumber = AddField(contactCard, "Phone number", "Enter phone number");

        right.Controls.Add(cvCard);
        right.Controls.Add(contactCard);

        content.Controls.Add(detailsCard, 0, 0);
        content.Controls.Add(right, 1, 0);
        return content;
    }

    private Control BuildSaveBar()
    {
        FlowLayoutPanel bar = new FlowLayoutPanel
        {
            Dock = DockStyle.Fill,
            FlowDirection = FlowDirection.RightToLeft,
            WrapContents = false,
            AutoSize = true,
            AutoSizeMode = AutoSizeMode.GrowAndShrink,
            BackColor = backgroundColor,
            Margin = Padding.Empty,
            Padding = Padding.Empty
        };

        btnSave = CreateButton(
            "✓  Save Profile",
            primaryColor,
            Color.White,
            AccentDark,
            new Size(S(200), S(50)));
        btnSave.Margin = Padding.Empty;
        btnSave.Font = new Font("Segoe UI Semibold", 10.5f);
        btnSave.Click += BtnSave_Click;

        bar.Controls.Add(btnSave);
        return bar;
    }

    // ---------- Building blocks ----------

    private CardTable CreateCard()
    {
        CardTable card = new CardTable
        {
            Dock = DockStyle.Fill,
            AutoSize = true,
            AutoSizeMode = AutoSizeMode.GrowAndShrink,
            Margin = new Padding(0, 0, 0, S(18)),
            Padding = new Padding(S(26), S(22), S(26), S(10)),
            BackColor = Color.White
        };
        card.ColumnCount = 1;
        card.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        return card;
    }

    private void AddHeading(CardTable card, string text)
    {
        card.Controls.Add(new Label
        {
            Text = text,
            Dock = DockStyle.Fill,
            AutoSize = true,
            Font = new Font("Segoe UI Semibold", 12.5f),
            ForeColor = textColor,
            Margin = new Padding(0, 0, 0, S(16))
        });
    }

    /// <summary>Adds a label and a bordered text field to a card and returns the text box.</summary>
    private TextBox AddField(
        CardTable card,
        string label,
        string placeholder,
        bool readOnly = false)
    {
        Label lbl = new Label
        {
            Text = label,
            Dock = DockStyle.Fill,
            AutoSize = true,
            Font = new Font("Segoe UI Semibold", 9.5f),
            ForeColor = mutedColor,
            Margin = new Padding(S(2), 0, 0, S(6))
        };

        TextBox txt = new TextBox
        {
            Font = new Font("Segoe UI", 10.5f),
            BorderStyle = BorderStyle.None,
            BackColor = readOnly ? FieldFillReadOnly : FieldFill,
            ForeColor = textColor,
            ReadOnly = readOnly,
            PlaceholderText = placeholder
        };

        Panel field = WrapField(txt, readOnly);

        card.Controls.Add(lbl);
        card.Controls.Add(field);
        return txt;
    }

    /// <summary>Borderless input inside a bordered field; the border turns teal on focus.</summary>
    private Panel WrapField(TextBox input, bool readOnly)
    {
        int padX = S(14);

        Panel field = new Panel
        {
            Dock = DockStyle.Fill,
            Height = input.Font.Height + S(28),
            Margin = new Padding(0, 0, 0, S(16)),
            BackColor = readOnly ? FieldFillReadOnly : FieldFill
        };

        bool focused = false;

        field.Paint += (_, e) =>
        {
            using Pen pen = new Pen(focused ? Accent : FieldBorder, focused ? 2f : 1f);
            e.Graphics.DrawRectangle(pen, 0, 0, field.Width - 1, field.Height - 1);
        };

        input.Enter += (_, _) => { focused = true; field.Invalidate(); };
        input.Leave += (_, _) => { focused = false; field.Invalidate(); };

        field.Controls.Add(input);
        field.Layout += (_, _) =>
        {
            input.Width = field.Width - padX * 2;
            input.Location = new Point(padX, (field.Height - input.Height) / 2);
        };

        return field;
    }

    private Button CreateButton(
        string text,
        Color backColor,
        Color foreColor,
        Color hoverColor,
        Size size)
    {
        Button button = new Button
        {
            Text = text,
            Size = size,
            BackColor = backColor,
            ForeColor = foreColor,
            FlatStyle = FlatStyle.Flat,
            Font = new Font("Segoe UI Semibold", 10),
            Cursor = Cursors.Hand,
            UseVisualStyleBackColor = false
        };

        button.FlatAppearance.BorderSize = 0;
        button.FlatAppearance.MouseOverBackColor = hoverColor;
        button.FlatAppearance.MouseDownBackColor = hoverColor;

        return button;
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

    private async Task LoadProfileAsync()
    {
        try
        {
            var student =
                await _profileService.GetProfileAsync(_userId);

            txtName.Text = student.User.FullName;
            txtEmail.Text = student.User.Email;
            txtStudentNumber.Text = student.StudentNumber;
            txtDegreeProgram.Text = student.DegreeProgram;
            txtPhoneNumber.Text = student.PhoneNumber ?? "";

            lblHeaderName.Text = student.User.FullName;

            lblAvatar.Text =
                string.IsNullOrWhiteSpace(student.User.FullName)
                    ? "S"
                    : student.User.FullName.Substring(0, 1).ToUpper();

            _currentCvPath = student.CVFilePath;
            _selectedCvPath = null;

            bool hasCv =
                !string.IsNullOrWhiteSpace(_currentCvPath)
                && File.Exists(_currentCvPath);

            lblCvStatus.Text = hasCv
                ? "✓  CV uploaded successfully"
                : "●  No CV uploaded";

            lblCvStatus.ForeColor = hasCv
                ? Color.FromArgb(35, 145, 90)
                : mutedColor;

            btnUploadCv.Text = hasCv
                ? "⬆  Update CV"
                : "⬆  Upload CV";

            btnDeleteCv.Enabled = hasCv;
        }
        catch (Exception ex)
        {
            MessageBox.Show(
                ex.Message,
                "Profile Loading Error",
                MessageBoxButtons.OK,
                MessageBoxIcon.Error);
        }
    }

    private void BtnUploadCv_Click(
        object? sender,
        EventArgs e)
    {
        using OpenFileDialog dialog = new OpenFileDialog
        {
            Title = "Select Your CV",
            Filter = "CV Files (*.pdf;*.doc;*.docx)|*.pdf;*.doc;*.docx",
            CheckFileExists = true,
            Multiselect = false,
            RestoreDirectory = true,
            InitialDirectory = @"C:\",
            AutoUpgradeEnabled = false
        };

        if (dialog.ShowDialog(this) != DialogResult.OK)
            return;

        string extension =
            Path.GetExtension(dialog.FileName).ToLowerInvariant();

        string[] allowedExtensions =
        {
            ".pdf",
            ".doc",
            ".docx"
        };

        if (!Array.Exists(
                allowedExtensions,
                x => x == extension))
        {
            MessageBox.Show(
                "Please select a PDF, DOC, or DOCX file.");

            return;
        }

        FileInfo fileInfo = new FileInfo(dialog.FileName);

        if (fileInfo.Length > 10 * 1024 * 1024)
        {
            MessageBox.Show(
                "CV file must not exceed 10 MB.");

            return;
        }

        _selectedCvPath = dialog.FileName;

        lblCvStatus.Text = "✓  Selected: " + fileInfo.Name;
        lblCvStatus.ForeColor = primaryColor;

        btnUploadCv.Text = "⬆  Change CV";
    }

    private async void BtnSave_Click(
        object? sender,
        EventArgs e)
    {
        if (string.IsNullOrWhiteSpace(txtStudentNumber.Text) ||
            string.IsNullOrWhiteSpace(txtDegreeProgram.Text))
        {
            MessageBox.Show(
                "Student number and degree program are required.",
                "Validation",
                MessageBoxButtons.OK,
                MessageBoxIcon.Warning);

            return;
        }

        try
        {
            btnSave.Enabled = false;

            string? finalCvPath = null;

            if (!string.IsNullOrWhiteSpace(_selectedCvPath))
            {
                string folder = Path.Combine(
                    Environment.GetFolderPath(
                        Environment.SpecialFolder.LocalApplicationData),
                    "InternshipTracker",
                    "StudentCVs");

                Directory.CreateDirectory(folder);

                string extension =
                    Path.GetExtension(_selectedCvPath);

                string destination = Path.Combine(
                    folder,
                    Guid.NewGuid().ToString() + extension);

                File.Copy(
                    _selectedCvPath,
                    destination,
                    true);

                finalCvPath = destination;
            }

            await _profileService.UpdateProfileAsync(
                _userId,
                txtStudentNumber.Text,
                txtDegreeProgram.Text,
                txtPhoneNumber.Text,
                finalCvPath);

            _selectedCvPath = null;

            await LoadProfileAsync();

            MessageBox.Show(
                "Your profile has been updated successfully.",
                "Success",
                MessageBoxButtons.OK,
                MessageBoxIcon.Information);
        }
        catch (Exception ex)
        {
            MessageBox.Show(
                ex.Message,
                "Profile Update Error",
                MessageBoxButtons.OK,
                MessageBoxIcon.Error);
        }
        finally
        {
            btnSave.Enabled = true;
        }
    }

    private async void BtnDeleteCv_Click(
        object? sender,
        EventArgs e)
    {
        DialogResult result = MessageBox.Show(
            "Are you sure you want to delete your CV?",
            "Confirm CV Deletion",
            MessageBoxButtons.YesNo,
            MessageBoxIcon.Warning);

        if (result != DialogResult.Yes)
            return;

        try
        {
            btnDeleteCv.Enabled = false;
            btnUploadCv.Enabled = false;
            btnSave.Enabled = false;

            if (!string.IsNullOrWhiteSpace(_selectedCvPath))
            {
                _selectedCvPath = null;

                await LoadProfileAsync();

                MessageBox.Show("Selected CV cancelled.");
                return;
            }

            await _profileService.RemoveCvAsync(_userId);

            _currentCvPath = null;
            _selectedCvPath = null;

            lblCvStatus.Text = "●  No CV uploaded";
            lblCvStatus.ForeColor = mutedColor;

            btnUploadCv.Text = "⬆  Upload CV";
            btnDeleteCv.Enabled = false;

            MessageBox.Show(
                "Your CV has been deleted successfully.",
                "Success",
                MessageBoxButtons.OK,
                MessageBoxIcon.Information);
        }
        catch (Exception ex)
        {
            MessageBox.Show(
                ex.Message,
                "CV Deletion Error",
                MessageBoxButtons.OK,
                MessageBoxIcon.Error);
        }
        finally
        {
            btnUploadCv.Enabled = true;
            btnSave.Enabled = true;
        }
    }

    // =====================================================================
    //  Supporting controls (painting only)
    // =====================================================================

    /// <summary>White rounded card with a hairline border; stacks its children in rows.</summary>
    private sealed class CardTable : TableLayoutPanel
    {
        public CardTable()
        {
            DoubleBuffered = true;
            ResizeRedraw = true;
        }

        protected override void OnPaintBackground(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.Clear(Parent?.BackColor ?? Background);
            g.SmoothingMode = SmoothingMode.AntiAlias;

            Rectangle body = new Rectangle(0, 0, Width - 1, Height - 1);
            using GraphicsPath path = RoundedRect(body, S(this, 14));
            using SolidBrush fill = new SolidBrush(Color.White);
            using Pen border = new Pen(CardBorder, 1f);

            g.FillPath(fill, path);
            g.DrawPath(border, path);
        }
    }

    /// <summary>Label that paints its text on a round, tinted avatar.</summary>
    private sealed class AvatarLabel : Label
    {
        public AvatarLabel()
        {
            DoubleBuffered = true;
            ResizeRedraw = true;
        }

        protected override void OnPaintBackground(PaintEventArgs e)
        {
            e.Graphics.Clear(Parent?.BackColor ?? Color.White);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;

            using SolidBrush fill = new SolidBrush(AccentSoft);
            e.Graphics.FillEllipse(fill, 0, 0, Width - 1, Height - 1);

            TextRenderer.DrawText(e.Graphics, Text, Font, ClientRectangle, ForeColor,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter |
                TextFormatFlags.NoPadding);
        }
    }
}
