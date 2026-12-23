
using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Reflection;
using System.Threading.Tasks;
using System.Windows.Forms;
using InternshipTracker.Business.Services;
using InternshipTracker.Domain.Entities;
using InternshipTracker.UI.Services;

namespace InternshipTracker.UI.Forms;

public class StudentAvailableInternshipsForm : Form
{
    // ---------- Design tokens ----------
    private static readonly Color Ink = Color.FromArgb(27, 42, 65);
    private static readonly Color Accent = Color.FromArgb(14, 138, 125);
    private static readonly Color AccentDark = Color.FromArgb(10, 110, 100);
    private static readonly Color AccentSoft = Color.FromArgb(224, 244, 241);
    private static readonly Color Background = Color.FromArgb(243, 245, 249);
    private static readonly Color CardBorder = Color.FromArgb(222, 228, 237);
    private static readonly Color FieldFill = Color.FromArgb(250, 251, 253);
    private static readonly Color FieldBorder = Color.FromArgb(205, 213, 225);
    private static readonly Color TextColor = Color.FromArgb(55, 65, 81);
    private static readonly Color Muted = Color.FromArgb(107, 122, 144);

    private readonly StudentInternshipService _internshipService;
    private readonly StudentApplicationService _applicationService;
    private readonly int _userId;

    private readonly DataGridView _internshipsGrid = new();
    private readonly TextBox _descriptionTextBox = new();
    private readonly TextBox _skillsTextBox = new();
    private readonly Label _messageLabel = new();

    // Automatic refresh management.
    private bool _isLoading;
    private bool _reloadPending;
    private bool _isClosing;

    public StudentAvailableInternshipsForm(
        StudentInternshipService internshipService,
        StudentApplicationService applicationService,
        int userId)
    {
        _internshipService = internshipService;
        _applicationService = applicationService;
        _userId = userId;

        InitializeUI();

        Shown += StudentAvailableInternshipsForm_Shown;

        // Subscribe to application-wide data changes.
        DataChangeEvents.DataChanged += OnDataChanged;

        // Unsubscribe when the form closes.
        FormClosed += StudentAvailableInternshipsForm_FormClosed;
    }

    private async void StudentAvailableInternshipsForm_Shown(
        object? sender,
        EventArgs e)
    {
        await LoadInternshipsAsync();
    }

    private void StudentAvailableInternshipsForm_FormClosed(
        object? sender,
        FormClosedEventArgs e)
    {
        _isClosing = true;

        DataChangeEvents.DataChanged -= OnDataChanged;
    }

    // =====================================================================
    // Automatic data refresh
    // =====================================================================

    private void OnDataChanged(string entityType, int entityId)
    {
        if (_isClosing || IsDisposed || !IsHandleCreated)
            return;

        // Only internship changes affect this list.
        if (!string.Equals(
                entityType,
                "Internship",
                StringComparison.OrdinalIgnoreCase))
        {
            return;
        }

        if (InvokeRequired)
        {
            try
            {
                BeginInvoke(new Action(() =>
                {
                    if (!_isClosing && !IsDisposed)
                        _ = LoadInternshipsAsync();
                }));
            }
            catch (InvalidOperationException)
            {
                // The form may be closing.
            }

            return;
        }

        _ = LoadInternshipsAsync();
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
    // UI
    // =====================================================================

    private void InitializeUI()
    {
        AutoScaleMode = AutoScaleMode.None;

        Text = "Available Internships";
        StartPosition = FormStartPosition.CenterParent;
        BackColor = Background;
        Font = new Font("Segoe UI", 9.5f);

        Rectangle area = Screen.FromPoint(Cursor.Position).WorkingArea;

        Size = new Size(
            Math.Min(S(1180), area.Width - S(40)),
            Math.Min(S(800), area.Height - S(40)));

        MinimumSize = new Size(
            Math.Min(S(900), area.Width),
            Math.Min(S(620), area.Height));

        TableLayoutPanel root = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 1,
            RowCount = 4,
            Padding = new Padding(S(32), S(26), S(32), S(22)),
            BackColor = Background
        };

        root.ColumnStyles.Add(
            new ColumnStyle(SizeType.Percent, 100));

        root.RowStyles.Add(
            new RowStyle(SizeType.AutoSize));

        root.RowStyles.Add(
            new RowStyle(SizeType.Percent, 58));

        root.RowStyles.Add(
            new RowStyle(SizeType.Percent, 42));

        root.RowStyles.Add(
            new RowStyle(SizeType.AutoSize));

        root.Controls.Add(BuildHeader(), 0, 0);
        root.Controls.Add(BuildListCard(), 0, 1);
        root.Controls.Add(BuildDetailsCard(), 0, 2);
        root.Controls.Add(BuildActionBar(), 0, 3);

        Controls.Add(root);
    }

    private Control BuildHeader()
    {
        FlowLayoutPanel header = new FlowLayoutPanel
        {
            Dock = DockStyle.Fill,
            FlowDirection = FlowDirection.TopDown,
            WrapContents = false,
            AutoSize = true,
            AutoSizeMode = AutoSizeMode.GrowAndShrink,
            BackColor = Background,
            Margin = new Padding(0, 0, 0, S(18)),
            Padding = Padding.Empty
        };

        Label heading = new Label
        {
            Text = "Available internships",
            AutoSize = true,
            Font = new Font("Segoe UI Semibold", 22),
            ForeColor = Ink,
            Margin = new Padding(0, 0, 0, S(2))
        };

        Label subtitle = new Label
        {
            Text = "Explore opportunities and apply for internships.",
            AutoSize = true,
            Font = new Font("Segoe UI", 10),
            ForeColor = Muted,
            Margin = new Padding(S(3), 0, 0, 0)
        };

        header.Controls.Add(heading);
        header.Controls.Add(subtitle);

        return header;
    }

    private Control BuildListCard()
    {
        CardPanel card = CreateCard();

        Label listHeading =
            CreateSectionHeading("Internship opportunities");

        listHeading.Dock = DockStyle.Top;

        StyleGrid();

        card.Controls.Add(_internshipsGrid);
        card.Controls.Add(listHeading);

        return card;
    }

    private void StyleGrid()
    {
        typeof(DataGridView)
            .GetProperty(
                "DoubleBuffered",
                BindingFlags.Instance | BindingFlags.NonPublic)
            ?.SetValue(_internshipsGrid, true);

        _internshipsGrid.Dock = DockStyle.Fill;
        _internshipsGrid.BackgroundColor = Color.White;
        _internshipsGrid.BorderStyle = BorderStyle.None;
        _internshipsGrid.ReadOnly = true;
        _internshipsGrid.AllowUserToAddRows = false;
        _internshipsGrid.AllowUserToDeleteRows = false;
        _internshipsGrid.AllowUserToResizeRows = false;
        _internshipsGrid.RowHeadersVisible = false;
        _internshipsGrid.MultiSelect = false;

        _internshipsGrid.SelectionMode =
            DataGridViewSelectionMode.FullRowSelect;

        _internshipsGrid.AutoSizeColumnsMode =
            DataGridViewAutoSizeColumnsMode.Fill;

        _internshipsGrid.EnableHeadersVisualStyles = false;

        _internshipsGrid.ColumnHeadersHeightSizeMode =
            DataGridViewColumnHeadersHeightSizeMode.DisableResizing;

        _internshipsGrid.ColumnHeadersHeight = S(44);

        _internshipsGrid.ColumnHeadersBorderStyle =
            DataGridViewHeaderBorderStyle.None;

        _internshipsGrid.CellBorderStyle =
            DataGridViewCellBorderStyle.SingleHorizontal;

        _internshipsGrid.RowTemplate.Height = S(42);
        _internshipsGrid.GridColor =
            Color.FromArgb(232, 236, 242);

        _internshipsGrid.ColumnHeadersDefaultCellStyle.BackColor =
            Background;

        _internshipsGrid.ColumnHeadersDefaultCellStyle.ForeColor =
            Muted;

        _internshipsGrid.ColumnHeadersDefaultCellStyle.SelectionBackColor =
            Background;

        _internshipsGrid.ColumnHeadersDefaultCellStyle.SelectionForeColor =
            Muted;

        _internshipsGrid.ColumnHeadersDefaultCellStyle.Font =
            new Font("Segoe UI Semibold", 9.5f);

        _internshipsGrid.ColumnHeadersDefaultCellStyle.Alignment =
            DataGridViewContentAlignment.MiddleLeft;

        _internshipsGrid.ColumnHeadersDefaultCellStyle.Padding =
            new Padding(S(10), 0, S(10), 0);

        _internshipsGrid.DefaultCellStyle.BackColor = Color.White;
        _internshipsGrid.DefaultCellStyle.Font =
            new Font("Segoe UI", 10);

        _internshipsGrid.DefaultCellStyle.ForeColor = TextColor;

        _internshipsGrid.DefaultCellStyle.SelectionBackColor =
            AccentSoft;

        _internshipsGrid.DefaultCellStyle.SelectionForeColor = Ink;

        _internshipsGrid.DefaultCellStyle.Padding =
            new Padding(S(10), 0, S(10), 0);

        _internshipsGrid.Columns.Add("Id", "ID");
        _internshipsGrid.Columns.Add("Title", "Internship Title");
        _internshipsGrid.Columns.Add("Company", "Company");
        _internshipsGrid.Columns.Add("Positions", "Available Positions");
        _internshipsGrid.Columns.Add("ClosingDate", "Closing Date");

        _internshipsGrid.Columns["Id"]!.FillWeight = 35;
        _internshipsGrid.Columns["Title"]!.FillWeight = 150;
        _internshipsGrid.Columns["Company"]!.FillWeight = 110;
        _internshipsGrid.Columns["Positions"]!.FillWeight = 75;
        _internshipsGrid.Columns["ClosingDate"]!.FillWeight = 80;

        _internshipsGrid.SelectionChanged +=
            InternshipsGrid_SelectionChanged;

        _internshipsGrid.CellClick +=
            InternshipsGrid_CellClick;
    }

    private Control BuildDetailsCard()
    {
        CardPanel card = CreateCard();

        TableLayoutPanel layout = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 2,
            RowCount = 2,
            BackColor = Color.White
        };

        layout.ColumnStyles.Add(
            new ColumnStyle(SizeType.Percent, 50));

        layout.ColumnStyles.Add(
            new ColumnStyle(SizeType.Percent, 50));

        layout.RowStyles.Add(
            new RowStyle(SizeType.AutoSize));

        layout.RowStyles.Add(
            new RowStyle(SizeType.Percent, 100));

        Label descriptionLabel =
            CreateSectionHeading("Internship description");

        descriptionLabel.Dock = DockStyle.Fill;

        Label skillsLabel =
            CreateSectionHeading("Required skills");

        skillsLabel.Dock = DockStyle.Fill;
        skillsLabel.Margin = new Padding(S(10), 0, 0, 0);

        Control descriptionField =
            WrapReadOnlyBox(_descriptionTextBox);

        descriptionField.Margin =
            new Padding(0, 0, S(10), 0);

        Control skillsField =
            WrapReadOnlyBox(_skillsTextBox);

        skillsField.Margin =
            new Padding(S(10), 0, 0, 0);

        layout.Controls.Add(descriptionLabel, 0, 0);
        layout.Controls.Add(skillsLabel, 1, 0);
        layout.Controls.Add(descriptionField, 0, 1);
        layout.Controls.Add(skillsField, 1, 1);

        card.Controls.Add(layout);

        return card;
    }

    private Control BuildActionBar()
    {
        FlowLayoutPanel bar = new FlowLayoutPanel
        {
            Dock = DockStyle.Fill,
            FlowDirection = FlowDirection.LeftToRight,
            WrapContents = false,
            AutoSize = true,
            AutoSizeMode = AutoSizeMode.GrowAndShrink,
            BackColor = Background,
            Margin = new Padding(0, S(2), 0, 0),
            Padding = Padding.Empty
        };

        Button applyButton = CreateButton(
            "Apply for internship",
            new Size(S(210), S(48)),
            outlined: false);

        applyButton.Margin =
            new Padding(0, 0, S(12), 0);

        applyButton.Click += async (_, _) =>
            await ApplyForInternshipAsync();

        Button refreshButton = CreateButton(
            "Refresh",
            new Size(S(130), S(48)),
            outlined: true);

        refreshButton.Margin =
            new Padding(0, 0, S(20), 0);

        refreshButton.Click += async (_, _) =>
            await LoadInternshipsAsync();

        _messageLabel.AutoSize = false;
        _messageLabel.AutoEllipsis = true;
        _messageLabel.Size = new Size(S(620), S(48));
        _messageLabel.Margin = Padding.Empty;
        _messageLabel.Font = new Font("Segoe UI", 10);
        _messageLabel.ForeColor = Muted;
        _messageLabel.TextAlign = ContentAlignment.MiddleLeft;

        bar.Controls.Add(applyButton);
        bar.Controls.Add(refreshButton);
        bar.Controls.Add(_messageLabel);

        return bar;
    }

    // =====================================================================
    // Building blocks
    // =====================================================================

    private CardPanel CreateCard()
    {
        return new CardPanel
        {
            Dock = DockStyle.Fill,
            Margin = new Padding(0, 0, 0, S(18)),
            Padding = new Padding(S(22), S(18), S(22), S(20)),
            BackColor = Color.White
        };
    }

    private Label CreateSectionHeading(string text)
    {
        return new Label
        {
            Text = text,
            AutoSize = false,
            Height = S(36),
            TextAlign = ContentAlignment.MiddleLeft,
            Font = new Font("Segoe UI Semibold", 11.5f),
            ForeColor = Ink,
            BackColor = Color.White,
            Padding = new Padding(S(2), 0, 0, 0)
        };
    }

    private Panel WrapReadOnlyBox(TextBox textBox)
    {
        textBox.Multiline = true;
        textBox.ReadOnly = true;
        textBox.ScrollBars = ScrollBars.Vertical;
        textBox.BorderStyle = BorderStyle.None;
        textBox.BackColor = FieldFill;
        textBox.ForeColor = TextColor;
        textBox.Font = new Font("Segoe UI", 10);
        textBox.Dock = DockStyle.Fill;

        Panel field = new Panel
        {
            Dock = DockStyle.Fill,
            BackColor = FieldFill,
            Padding = new Padding(
                S(14), S(10), S(14), S(10))
        };

        field.Paint += (_, e) =>
        {
            using Pen pen = new Pen(FieldBorder, 1f);

            e.Graphics.DrawRectangle(
                pen,
                0,
                0,
                field.Width - 1,
                field.Height - 1);
        };

        field.Controls.Add(textBox);

        return field;
    }

    private Button CreateButton(
        string text,
        Size size,
        bool outlined)
    {
        var button = new Button
        {
            Text = text,
            Size = size,
            BackColor = outlined ? Color.White : Accent,
            ForeColor = outlined ? Accent : Color.White,
            Font = new Font("Segoe UI Semibold", 10),
            FlatStyle = FlatStyle.Flat,
            Cursor = Cursors.Hand,
            UseVisualStyleBackColor = false
        };

        if (outlined)
        {
            button.FlatAppearance.BorderColor = Accent;
            button.FlatAppearance.BorderSize = 1;
            button.FlatAppearance.MouseOverBackColor = AccentSoft;
            button.FlatAppearance.MouseDownBackColor = AccentSoft;
        }
        else
        {
            button.FlatAppearance.BorderSize = 0;
            button.FlatAppearance.MouseOverBackColor = AccentDark;
            button.FlatAppearance.MouseDownBackColor = AccentDark;
        }

        return button;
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
    // Internship loading
    // =====================================================================

    private async Task LoadInternshipsAsync()
    {
        if (_isClosing || IsDisposed)
            return;

        // Queue another refresh if a request is already running.
        if (_isLoading)
        {
            _reloadPending = true;
            return;
        }

        _isLoading = true;

        try
        {
            do
            {
                _reloadPending = false;

                var internships =
                    await _internshipService.GetAvailableInternshipsAsync();

                if (_isClosing || IsDisposed)
                    return;

                _internshipsGrid.Rows.Clear();

                foreach (var internship in internships)
                {
                    int rowIndex = _internshipsGrid.Rows.Add(
                        internship.Id,
                        internship.Title,
                        internship.Company?.CompanyName ?? "Unknown",
                        internship.AvailablePositions,
                        internship.ClosingDate.ToString("dd-MMM-yyyy"));

                    _internshipsGrid.Rows[rowIndex].Tag = internship;
                }

                _descriptionTextBox.Clear();
                _skillsTextBox.Clear();

                _messageLabel.Text =
                    _internshipsGrid.Rows.Count == 0
                        ? "No internships are currently available."
                        : $"Found {_internshipsGrid.Rows.Count} available internships.";

            }
            while (_reloadPending && !_isClosing && !IsDisposed);
        }
        catch (Exception ex)
        {
            if (!_isClosing && !IsDisposed)
            {
                MessageBox.Show(
                    ex.Message,
                    "Loading Error",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Error);
            }
        }
        finally
        {
            _isLoading = false;

            // Process any refresh requested during the final operation.
            if (_reloadPending && !_isClosing && !IsDisposed)
            {
                _reloadPending = false;
                _ = LoadInternshipsAsync();
            }
        }
    }

    // =====================================================================
    // Selection handling
    // =====================================================================

    private void InternshipsGrid_SelectionChanged(
        object? sender,
        EventArgs e)
    {
        DisplaySelectedInternship();
    }

    private void InternshipsGrid_CellClick(
        object? sender,
        DataGridViewCellEventArgs e)
    {
        if (e.RowIndex < 0)
            return;

        DisplaySelectedInternship();
    }

    private void DisplaySelectedInternship()
    {
        if (_internshipsGrid.CurrentRow == null)
        {
            _descriptionTextBox.Clear();
            _skillsTextBox.Clear();
            return;
        }

        var internship =
            _internshipsGrid.CurrentRow.Tag as Internship;

        if (internship == null)
            return;

        _descriptionTextBox.Text =
            internship.Description ?? "No description available.";

        _skillsTextBox.Text =
            internship.RequiredSkills ?? "No specific skills listed.";
    }

    // =====================================================================
    // Apply for internship
    // =====================================================================

    private async Task ApplyForInternshipAsync()
    {
        if (_internshipsGrid.CurrentRow == null)
        {
            MessageBox.Show(
                "Please select an internship first.",
                "No Selection",
                MessageBoxButtons.OK,
                MessageBoxIcon.Warning);

            return;
        }

        var internship =
            _internshipsGrid.CurrentRow.Tag as Internship;

        if (internship == null)
            return;

        using var dialog =
            new StudentApplyDialog(internship.Title);

        if (dialog.ShowDialog(this) != DialogResult.OK)
            return;

        try
        {
            var application = await _applicationService.ApplyAsync(
                _userId,
                internship.Id,
                dialog.CoverLetter);

            MessageBox.Show(
                $"Your application was submitted successfully!\n\n" +
                $"Application ID: {application.Id}",
                "Application Submitted",
                MessageBoxButtons.OK,
                MessageBoxIcon.Information);

            _messageLabel.Text =
                $"Successfully applied for {internship.Title}.";
        }
        catch (Exception ex)
        {
            MessageBox.Show(
                ex.Message,
                "Application Failed",
                MessageBoxButtons.OK,
                MessageBoxIcon.Warning);
        }
    }

    // =====================================================================
    // Supporting types
    // =====================================================================

    private sealed class CardPanel : Panel
    {
        public CardPanel()
        {
            DoubleBuffered = true;
            ResizeRedraw = true;
        }

        protected override void OnPaintBackground(
            PaintEventArgs e)
        {
            Graphics g = e.Graphics;

            g.Clear(Parent?.BackColor ?? Background);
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

    // =====================================================================
    // Application dialog
    // =====================================================================

    private class StudentApplyDialog : Form
    {
        private readonly TextBox _coverLetterTextBox = new();

        public string? CoverLetter =>
            string.IsNullOrWhiteSpace(_coverLetterTextBox.Text)
                ? null
                : _coverLetterTextBox.Text.Trim();

        public StudentApplyDialog(string internshipTitle)
        {
            AutoScaleMode = AutoScaleMode.None;

            Text = "Apply for Internship";
            Size = new Size(S(this, 600), S(this, 520));
            StartPosition = FormStartPosition.CenterParent;
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false;
            MinimizeBox = false;
            BackColor = Background;
            Font = new Font("Segoe UI", 9.5f);

            TableLayoutPanel layout = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 1,
                RowCount = 4,
                Padding = new Padding(
                    S(this, 30),
                    S(this, 26),
                    S(this, 30),
                    S(this, 24)),
                BackColor = Background
            };

            layout.ColumnStyles.Add(
                new ColumnStyle(SizeType.Percent, 100));

            layout.RowStyles.Add(
                new RowStyle(SizeType.AutoSize));

            layout.RowStyles.Add(
                new RowStyle(SizeType.AutoSize));

            layout.RowStyles.Add(
                new RowStyle(SizeType.Percent, 100));

            layout.RowStyles.Add(
                new RowStyle(SizeType.AutoSize));

            FlowLayoutPanel header = new FlowLayoutPanel
            {
                Dock = DockStyle.Fill,
                FlowDirection = FlowDirection.TopDown,
                WrapContents = false,
                AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowAndShrink,
                BackColor = Background,
                Margin = new Padding(0, 0, 0, S(this, 20)),
                Padding = Padding.Empty
            };

            Label heading = new Label
            {
                Text = "Submit your application",
                AutoSize = true,
                Font = new Font("Segoe UI Semibold", 17),
                ForeColor = Ink,
                Margin = new Padding(0, 0, 0, S(this, 2))
            };

            Label subtitle = new Label
            {
                Text = internshipTitle,
                AutoSize = true,
                MaximumSize = new Size(S(this, 520), 0),
                Font = new Font("Segoe UI Semibold", 10),
                ForeColor = Accent,
                Margin = new Padding(S(this, 2), 0, 0, 0)
            };

            header.Controls.Add(heading);
            header.Controls.Add(subtitle);

            Label instruction = new Label
            {
                Text = "Cover letter (optional)",
                AutoSize = true,
                Font = new Font("Segoe UI Semibold", 10),
                ForeColor = Ink,
                Margin = new Padding(
                    S(this, 2), 0, 0, S(this, 8))
            };

            _coverLetterTextBox.Multiline = true;
            _coverLetterTextBox.ScrollBars = ScrollBars.Vertical;
            _coverLetterTextBox.Font = new Font("Segoe UI", 10.5f);
            _coverLetterTextBox.BorderStyle = BorderStyle.None;
            _coverLetterTextBox.BackColor = FieldFill;
            _coverLetterTextBox.ForeColor = Ink;
            _coverLetterTextBox.Dock = DockStyle.Fill;

            Panel field = new Panel
            {
                Dock = DockStyle.Fill,
                BackColor = FieldFill,
                Margin = new Padding(
                    0, 0, 0, S(this, 20)),
                Padding = new Padding(
                    S(this, 14),
                    S(this, 12),
                    S(this, 14),
                    S(this, 12))
            };

            bool focused = false;

            field.Paint += (_, e) =>
            {
                using Pen pen = new Pen(
                    focused ? Accent : FieldBorder,
                    focused ? 2f : 1f);

                e.Graphics.DrawRectangle(
                    pen,
                    0,
                    0,
                    field.Width - 1,
                    field.Height - 1);
            };

            _coverLetterTextBox.Enter += (_, _) =>
            {
                focused = true;
                field.Invalidate();
            };

            _coverLetterTextBox.Leave += (_, _) =>
            {
                focused = false;
                field.Invalidate();
            };

            field.Controls.Add(_coverLetterTextBox);

            var submitButton = new Button
            {
                Text = "Submit application",
                Size = new Size(S(this, 190), S(this, 46)),
                Margin = Padding.Empty,
                BackColor = Accent,
                ForeColor = Color.White,
                Font = new Font("Segoe UI Semibold", 10),
                FlatStyle = FlatStyle.Flat,
                DialogResult = DialogResult.OK,
                Cursor = Cursors.Hand,
                UseVisualStyleBackColor = false
            };

            submitButton.FlatAppearance.BorderSize = 0;
            submitButton.FlatAppearance.MouseOverBackColor = AccentDark;
            submitButton.FlatAppearance.MouseDownBackColor = AccentDark;

            var cancelButton = new Button
            {
                Text = "Cancel",
                Size = new Size(S(this, 120), S(this, 46)),
                Margin = new Padding(0, 0, S(this, 12), 0),
                BackColor = Color.White,
                ForeColor = Accent,
                Font = new Font("Segoe UI Semibold", 10),
                FlatStyle = FlatStyle.Flat,
                DialogResult = DialogResult.Cancel,
                Cursor = Cursors.Hand,
                UseVisualStyleBackColor = false
            };

            cancelButton.FlatAppearance.BorderColor = Accent;
            cancelButton.FlatAppearance.BorderSize = 1;
            cancelButton.FlatAppearance.MouseOverBackColor = AccentSoft;
            cancelButton.FlatAppearance.MouseDownBackColor = AccentSoft;

            FlowLayoutPanel buttons = new FlowLayoutPanel
            {
                Dock = DockStyle.Fill,
                FlowDirection = FlowDirection.RightToLeft,
                WrapContents = false,
                AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowAndShrink,
                BackColor = Background,
                Margin = Padding.Empty,
                Padding = Padding.Empty
            };

            buttons.Controls.Add(submitButton);
            buttons.Controls.Add(cancelButton);

            layout.Controls.Add(header, 0, 0);
            layout.Controls.Add(instruction, 0, 1);
            layout.Controls.Add(field, 0, 2);
            layout.Controls.Add(buttons, 0, 3);

            Controls.Add(layout);

            AcceptButton = submitButton;
            CancelButton = cancelButton;
        }

        private static int S(Control control, int value)
        {
            return (int)Math.Round(value * control.DeviceDpi / 96.0);
        }
    }
}
